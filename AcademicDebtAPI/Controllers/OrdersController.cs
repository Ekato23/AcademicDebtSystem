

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
    public class OrdersController : ControllerBase
    {
        private readonly AppDbContext _context;
        private readonly TeachersService _teachers;
        private readonly LocalCatalogService _catalog;

        public OrdersController(AppDbContext context, TeachersService teachers, LocalCatalogService catalog)
        {
            _context = context;
            _teachers = teachers;
            _catalog = catalog;
        }

        // Получить все распоряжения
        [HttpGet]
        public async Task<IActionResult> GetAll()
        {
            var orders = await _context.Orders
                .AsNoTracking()
                .ToListAsync();

            return Ok(orders);
        }

        // Получить распоряжение по ID
        [HttpGet("{id}")]
        public async Task<IActionResult> GetById(long id)
        {
            var order = await _context.Orders
                .FindAsync(id);

            if (order == null)
                return NotFound("Распоряжение не найдено");

            return Ok(order);
        }

        // Создать распоряжение
        [HttpPost]
        public async Task<IActionResult> Create(
            [FromBody] CreateOrderRequest request)
        {
            if (string.IsNullOrWhiteSpace(request.Number))
                return BadRequest("Укажите номер распоряжения");

            var exists = await _context.Orders
                .AnyAsync(x => x.Number == request.Number);

            if (exists)
                return BadRequest("Распоряжение с таким номером уже существует");

            var teacher = await _teachers.GetTeacherByIdAsync(request.CreatedBy, HttpContext.RequestAborted);
            if (teacher == null) return BadRequest("Преподаватель не найден");
            await _catalog.EnsureTeacherAsync(teacher, HttpContext.RequestAborted);

            var order = new Order
            {
                Number = request.Number,
                CreatedBy = request.CreatedBy,
                CreatedAt = DateTime.Now,
                FilePath = request.FilePath
            };

            _context.Orders.Add(order);

            await _context.SaveChangesAsync();

            return CreatedAtAction(
                nameof(GetById),
                new { id = order.Id },
                order);
        }

        // Изменить данные распоряжения
        [HttpPut("{id}")]
        public async Task<IActionResult> Update(
            long id,
            [FromBody] UpdateOrderRequest request)
        {
            var order = await _context.Orders.FindAsync(id);

            if (order == null)
                return NotFound("Распоряжение не найдено");

            if (string.IsNullOrWhiteSpace(request.Number))
                return BadRequest("Укажите номер распоряжения");

            var numberExists = await _context.Orders
                .AnyAsync(x =>
                    x.Number == request.Number &&
                    x.Id != id);

            if (numberExists)
                return BadRequest("Такой номер уже используется");

            order.Number = request.Number;
            order.FilePath = request.FilePath;

            await _context.SaveChangesAsync();

            return Ok(order);
        }
    }

    public class CreateOrderRequest
    {
        public string Number { get; set; } = null!;
        public long CreatedBy { get; set; }
        public string? FilePath { get; set; }
    }

    public class UpdateOrderRequest
    {
        public string Number { get; set; } = null!;
        public string? FilePath { get; set; }
    }
}
