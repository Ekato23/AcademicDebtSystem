
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using AcademicDebtAPI.Classes;

namespace AcademicDebtAPI.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class TeachersController : ControllerBase
    {
        private readonly RetakeFlowContext _context;

        public TeachersController(RetakeFlowContext context)
        {
            _context = context;
        }

        [HttpGet]
        public async Task<IActionResult> GetAll()
        {
            var teachers = await _context.Teachers
                .AsNoTracking()
                .ToListAsync();

            return Ok(teachers);
        }

        [HttpGet("{id}")]
        public async Task<IActionResult> GetById(long id)
        {
            var teacher = await _context.Teachers
                .AsNoTracking()
                .FirstOrDefaultAsync(x => x.Id == id);

            if (teacher == null)
                return NotFound("Преподаватель не найден");

            return Ok(teacher);
        }
    }
}
