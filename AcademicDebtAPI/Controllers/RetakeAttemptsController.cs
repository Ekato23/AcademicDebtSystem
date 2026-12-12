
using AcademicDebtAPI.Data;
using AcademicDebtAPI.Models;
using Common.Enums;
using Common.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AcademicDebtAPI.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class RetakeAttemptsController : ControllerBase
    {
        private readonly AppDbContext _context;

        public RetakeAttemptsController(AppDbContext context)
        {
            _context = context;
        }

        // Получить все попытки
        [HttpGet]
        public async Task<IActionResult> GetAll()
        {
            var attempts = await _context.RetakeAttempts
                .AsNoTracking()
                .ToListAsync();

            return Ok(attempts);
        }

        // Получить попытку по ID
        [HttpGet("{id}")]
        public async Task<IActionResult> GetById(long id)
        {
            var attempt = await _context.RetakeAttempts
                .FindAsync(id);

            if (attempt == null)
                return NotFound("Попытка не найдена");

            return Ok(attempt);
        }

        // Получить все попытки конкретной задолженности
        [HttpGet("debt/{debtId}")]
        public async Task<IActionResult> GetByDebt(long debtId)
        {
            var attempts = await _context.RetakeAttempts
                .AsNoTracking()
                .Where(x => x.DebtId == debtId)
                .OrderBy(x => x.AttemptNumber)
                .ToListAsync();

            return Ok(attempts);
        }

        // Создать попытку пересдачи
        [HttpPost]
        public async Task<IActionResult> Create(
            [FromBody] RetakeAttempt attempt)
        {
            if (attempt.AttemptNumber < 1 ||
                attempt.AttemptNumber > 2)
                return BadRequest("Номер попытки должен быть 1 или 2");

            if (attempt.AttemptNumber == 1 &&
                !string.IsNullOrWhiteSpace(attempt.Commission))
                return BadRequest("Первая попытка проводится без комиссии");

            if (attempt.AttemptNumber == 2 &&
                string.IsNullOrWhiteSpace(attempt.Commission))
                return BadRequest("Необходимо указать состав комиссии");

            var debtExists = await _context.Debts
                .AnyAsync(x => x.Id == attempt.DebtId);

            if (!debtExists)
                return BadRequest("Задолженность не найдена");

            var exists = await _context.RetakeAttempts
                .AnyAsync(x =>
                    x.DebtId == attempt.DebtId &&
                    x.AttemptNumber == attempt.AttemptNumber);

            if (exists)
                return BadRequest("Такая попытка уже существует");

            attempt.Id = 0;
            attempt.Result = RetakeResult.Pending;
            attempt.CompletedAt = null;

            _context.RetakeAttempts.Add(attempt);

            await _context.SaveChangesAsync();

            return CreatedAtAction(
                nameof(GetById),
                new { id = attempt.Id },
                attempt);
        }

        // Изменить дату, аудиторию и комиссию
        [HttpPut("{id}")]
        public async Task<IActionResult> Update(
            long id,
            [FromBody] UpdateRetakeAttemptRequest request)
        {
            var attempt = await _context.RetakeAttempts
                .FindAsync(id);

            if (attempt == null)
                return NotFound("Попытка не найдена");

            if (attempt.Result != RetakeResult.Pending)
                return BadRequest("Нельзя изменить завершённую пересдачу");

            if (attempt.AttemptNumber == 1 &&
                !string.IsNullOrWhiteSpace(request.Commission))
                return BadRequest("Для первой попытки комиссия не предусмотрена");

            if (attempt.AttemptNumber == 2 &&
                string.IsNullOrWhiteSpace(request.Commission))
                return BadRequest("Укажите состав комиссии");

            attempt.ScheduledAt = request.ScheduledAt;
            attempt.Room = request.Room;
            attempt.Commission = request.Commission;

            await _context.SaveChangesAsync();

            return Ok(attempt);
        }

        // Записать результат пересдачи
        [HttpPut("{id}/result")]
        public async Task<IActionResult> UpdateResult(
            long id,
            [FromBody] UpdateRetakeResultRequest request)
        {
            var attempt = await _context.RetakeAttempts
                .FindAsync(id);

            if (attempt == null)
                return NotFound("Попытка не найдена");

            if (attempt.Result != RetakeResult.Pending)
                return BadRequest("Результат уже был внесён");

            if (!Enum.IsDefined(typeof(RetakeResult), request.Result) ||
                request.Result == RetakeResult.Pending)
                return BadRequest("Некорректный результат пересдачи");

            attempt.Result = request.Result;
            attempt.Grade = request.Grade;
            attempt.Comment = request.Comment;
            attempt.CompletedAt = DateTime.Now;

            await _context.SaveChangesAsync();

            return Ok(attempt);
        }
    }

    public class UpdateRetakeAttemptRequest
    {
        public DateTime ScheduledAt { get; set; }
        public string Room { get; set; } = null!;
        public string? Commission { get; set; }
    }

    public class UpdateRetakeResultRequest
    {
        public RetakeResult Result { get; set; }
        public string? Grade { get; set; }
        public string? Comment { get; set; }
    }
}
