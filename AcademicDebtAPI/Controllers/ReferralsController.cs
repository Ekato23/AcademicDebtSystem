
using AcademicDebtAPI.Data;
using AcademicDebtAPI.Services;
using Common.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AcademicDebtAPI.Controllers
{
    [ApiController]
    [ServiceFilter(typeof(ExternalApiExceptionFilter))]
    [Route("api/[controller]")]
    public class ReferralsController : ControllerBase
    {
        private readonly AppDbContext _context;
        private readonly TeachersService _teachers;
        private readonly LocalCatalogService _catalog;

        public ReferralsController(AppDbContext context, TeachersService teachers, LocalCatalogService catalog)
        {
            _context = context;
            _teachers = teachers;
            _catalog = catalog;
        }

        // Получить все направления
        [HttpGet]
        public async Task<IActionResult> GetAll()
        {
            var referrals = await _context.Referrals
                .AsNoTracking()
                .ToListAsync();

            return Ok(referrals);
        }

        // Получить направление по ID
        [HttpGet("{id}")]
        public async Task<IActionResult> GetById(int id)
        {
            var referral = await _context.Referrals
                .FindAsync(id);

            if (referral == null)
                return NotFound("Направление не найдено");

            return Ok(referral);
        }

        // Получить направление по попытке
        [HttpGet("attempt/{attemptId}")]
        public async Task<IActionResult> GetByAttempt(long attemptId)
        {
            var referral = await _context.Referrals
                .FirstOrDefaultAsync(x => x.AttemptId == attemptId);

            if (referral == null)
                return NotFound("Направление не найдено");

            return Ok(referral);
        }

        // Создать направление
        [HttpPost]
        public async Task<IActionResult> Create(
            [FromBody] CreateReferralRequest request)
        {
            if (string.IsNullOrWhiteSpace(request.Number))
                return BadRequest("Укажите номер направления");

            var attemptExists = await _context.RetakeAttempts
                .AnyAsync(x => x.Id == request.AttemptId);

            if (!attemptExists)
                return BadRequest("Попытка пересдачи не найдена");

            var teacher = await _teachers.GetTeacherByIdAsync(request.CreatedBy, HttpContext.RequestAborted);

            if (teacher == null)
                return BadRequest("Преподаватель не найден");

            var exists = await _context.Referrals
                .AnyAsync(x => x.AttemptId == request.AttemptId);

            if (exists)
                return BadRequest("Для этой попытки направление уже создано");

            await _catalog.EnsureTeacherAsync(teacher, HttpContext.RequestAborted);

            var referral = new Referral
            {
                AttemptId = request.AttemptId,
                Number = request.Number,
                CreatedBy = request.CreatedBy,
                CreatedAt = DateTime.Now,
                FilePath = request.FilePath
            };

            _context.Referrals.Add(referral);

            await _context.SaveChangesAsync();

            return CreatedAtAction(
                nameof(GetById),
                new { id = referral.Id },
                referral);
        }
    }

    public class CreateReferralRequest
    {
        public long AttemptId { get; set; }
        public string Number { get; set; } = null!;
        public long CreatedBy { get; set; }
        public string? FilePath { get; set; }
    }
}
