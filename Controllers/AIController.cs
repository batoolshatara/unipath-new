using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OpenAI.Responses;
using System.Text.Json;
using UniPath.Data;
using UniPath.Models;

#pragma warning disable OPENAI001
namespace UniPath.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class AIController : ControllerBase
    {
        private readonly ResponsesClient _client;
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public AIController(
            IConfiguration configuration,
            ApplicationDbContext context,
            UserManager<ApplicationUser> userManager)
        {
            string apiKey = configuration["OpenAI:ApiKey"]
                ?? throw new Exception("API Key is missing");

            _client = new ResponsesClient(apiKey);
            _context = context;
            _userManager = userManager;
        }

        // 1. بيانات طلاب
        [HttpGet("users")]
        public IActionResult GetUsers()
        {
            var users = new[]
            {
                new { FirstName = "أحمد", MiddleName = "محمد", LastName = "علي", BirthDate = "2001-05-12", Major = "Software Engineering", Courses = new[] { "Data Structures", "Operating Systems" } },
                new { FirstName = "سارة", MiddleName = "أحمد", LastName = "خالد", BirthDate = "2002-08-20", Major = "Computer Science", Courses = new[] { "Artificial Intelligence", "Computer Networks" } },
                new { FirstName = "عمر", MiddleName = "محمود", LastName = "حسن", BirthDate = "2000-03-15", Major = "Cybersecurity", Courses = new[] { "Advanced Cryptography", "Penetration Testing" } },
                new { FirstName = "فاطمة", MiddleName = "رائد", LastName = "السعيد", BirthDate = "2003-11-02", Major = "Computer Information Systems", Courses = new[] { "Systems Analysis and Design", "Advanced Databases" } },
                new { FirstName = "يوسف", MiddleName = "إبراهيم", LastName = "ناصر", BirthDate = "2001-01-25", Major = "Data Science", Courses = new[] { "Statistical Analysis", "Data Mining" } },
                new { FirstName = "مريم", MiddleName = "سامي", LastName = "العبدالله", BirthDate = "2002-07-14", Major = "Computer Engineering", Courses = new[] { "Logic Design", "Signals and Systems" } },
                new { FirstName = "حمزة", MiddleName = "توفيق", LastName = "العمري", BirthDate = "2000-09-30", Major = "Computer Science", Courses = new[] { "Advanced Algorithms", "Parallel Programming" } },
                new { FirstName = "لين", MiddleName = "بسام", LastName = "الخطيب", BirthDate = "2003-04-18", Major = "Web Design and Development", Courses = new[] { "Frontend Development", "Interactive Web Applications" } },
                new { FirstName = "خالد", MiddleName = "جمال", LastName = "التركماني", BirthDate = "2001-12-05", Major = "Networks and Communications", Courses = new[] { "Network Security", "Router Configuration" } },
                new { FirstName = "ريم", MiddleName = "معاذ", LastName = "الشريف", BirthDate = "2002-06-22", Major = "Software Engineering", Courses = new[] { "Advanced Software Engineering", "Software Testing and Quality Assurance" } }
            };

            return Ok(users);
        }

        [HttpPost("match-opportunity")]
        public async Task<IActionResult> MatchStudentWithOpportunity([FromBody] ChatRequest request)
        {
            if (string.IsNullOrWhiteSpace(request.Question))
                return BadRequest("Question is required");

            var currentUser = await _userManager.GetUserAsync(User);
            string studentId = currentUser?.Id ?? "682ae442-23b7-46d3-a945-2c83e5ef1ec0";

            var internships = await _context.Internships
                .AsNoTracking()
                .Include(i => i.Company)
                .Include(i => i.InternshipSkills)
                    .ThenInclude(s => s.Skill)
                .Select(i => new
                {
                    i.Id,
                    i.Title,
                    CompanyName = i.Company.Name,
                    i.Location,
                    i.Description,
                    Skills = i.InternshipSkills.Select(s => s.Skill.Name).ToList()
                })
                .ToListAsync();

            if (internships.Count == 0)
                return NotFound("No internships found in database.");

            string internshipsJson = JsonSerializer.Serialize(internships);

            string prompt = $@"
Based on the following student information:
""{request.Question}""

And these are the available internships in the UniPath database:
{internshipsJson}

Choose the single best Internship Id from the list above, calculate a MatchScore between 0 and 100 (decimal with up to 2 decimal places), and write a clear Explanation in English.
Return ONLY valid JSON with exact keys:
{{
  ""internshipId"": 2,
  ""matchScore"": 88.5,
  ""explanation"": ""Reason here""
}}";

            var options = new CreateResponseOptions
            {
                Model = "gpt-6-luna",
            };

            options.InputItems.Add(ResponseItem.CreateUserMessageItem(prompt));

            var response = await _client.CreateResponseAsync(options);
            string answer = response.Value.GetOutputText().Trim();

            if (answer.StartsWith("```"))
            {
                int firstNewLine = answer.IndexOf('\n');
                int lastFence = answer.LastIndexOf("```");
                if (firstNewLine != -1 && lastFence > firstNewLine)
                    answer = answer.Substring(firstNewLine + 1, lastFence - firstNewLine - 1).Trim();
            }

            using var doc = JsonDocument.Parse(answer);
            var root = doc.RootElement;

            int internshipId = root.GetProperty("internshipId").GetInt32();
            decimal matchScore = root.GetProperty("matchScore").GetDecimal();
            string explanation = root.GetProperty("explanation").GetString() ?? "";

            bool internshipExists = await _context.Internships.AnyAsync(i => i.Id == internshipId);
            if (!internshipExists)
                internshipId = internships.First().Id;

            var existing = await _context.InternshipRecommendations
                .FirstOrDefaultAsync(r => r.InternshipId == internshipId && r.StudentId == studentId);

            if (existing != null)
            {
                existing.MatchScore = matchScore;
                existing.Explanation = explanation;
                existing.CreatedAt = DateTime.Now;
            }
            else
            {
                _context.InternshipRecommendations.Add(new InternshipRecommendation
                {
                    InternshipId = internshipId,
                    StudentId = studentId,
                    MatchScore = matchScore,
                    Explanation = explanation,
                    CreatedAt = DateTime.Now
                });
            }

            await _context.SaveChangesAsync();

            return Ok(new
            {
                SavedToDatabase = true,
                StudentId = studentId,
                InternshipId = internshipId,
                MatchScore = matchScore,
                Explanation = explanation
            });
        }

        [HttpPost("Ask")]
        public async Task<IActionResult> AskAI([FromBody] ChatRequest request)
        {
            if (string.IsNullOrWhiteSpace(request.Question))
                return BadRequest("Question is required");

            var options = new CreateResponseOptions
            {
                Model = "gpt-6-luna",
                ReasoningOptions = new ResponseReasoningOptions
                {
                    ReasoningEffortLevel = ResponseReasoningEffortLevel.None
                }
            };

            options.InputItems.Add(ResponseItem.CreateUserMessageItem(request.Question));

            var response = await _client.CreateResponseAsync(options);
            string answer = response.Value.GetOutputText();

            return Ok(new
            {
                Question = request.Question,
                Answer = answer
            });
        }
    }
}