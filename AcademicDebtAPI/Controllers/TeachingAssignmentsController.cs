
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using AcademicDebtAPI.Classes;

namespace AcademicDebtAPI.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class TeachingAssignmentsController : ControllerBase
    {
        private readonly RetakeFlowContext _context;

        public TeachingAssignmentsController(RetakeFlowContext context)
        {
            _context = context;
        }

        [HttpGet]
        public async Task<IActionResult> GetAll()
        {
            var assignments = await _context.TeachingAssignments
                .AsNoTracking()
                .ToListAsync();

            return Ok(assignments);
        }

        [HttpGet("{id}")]
        public async Task<IActionResult> GetById(long id)
        {
            var assignment = await _context.TeachingAssignments
                .AsNoTracking()
                .FirstOrDefaultAsync(x => x.Id == id);

            if (assignment == null)
                return NotFound("Назначение не найдено");

            return Ok(assignment);
        }

        [HttpGet("teacher/{teacherId}")]
        public async Task<IActionResult> GetByTeacher(long teacherId)
        {
            var assignments = await _context.TeachingAssignments
                .AsNoTracking()
                .Where(x => x.TeacherId == teacherId)
                .ToListAsync();

            return Ok(assignments);
        }

        [HttpGet("group/{groupId}")]
        public async Task<IActionResult> GetByGroup(long groupId)
        {
            var assignments = await _context.TeachingAssignments
                .AsNoTracking()
                .Where(x => x.GroupId == groupId)
                .ToListAsync();

            return Ok(assignments);
        }
    }
}
