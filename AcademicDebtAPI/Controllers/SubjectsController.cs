
using AcademicDebtAPI.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AcademicDebtAPI.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class SubjectsController : ControllerBase
    {
        private readonly AppDbContext _context;

        public SubjectsController(AppDbContext context)
        {
            _context = context;
        }

        // Получить все дисциплины
        [HttpGet]
        public async Task<IActionResult> GetAll()
        {
            var subjects = await _context.Subjects
                .AsNoTracking()
                .Select(x => new
                {
                    x.Id,
                    x.Name,
                    x.Code,
                    x.Description,
                    x.AssessmentCriteria
                })
                .ToListAsync();

            return Ok(subjects);
        }

        // Получить дисциплину по ID
        [HttpGet("{id}")]
        public async Task<IActionResult> GetById(long id)
        {
            var subject = await _context.Subjects
                .AsNoTracking()
                .Where(x => x.Id == id)
                .Select(x => new
                {
                    x.Id,
                    x.Name,
                    x.Code,
                    x.Description,
                    x.AssessmentCriteria
                })
                .FirstOrDefaultAsync();

            if (subject == null)
                return NotFound("Дисциплина не найдена");

            return Ok(subject);
        }
    }
}
