
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using UniPath.Data;
using UniPath.Models;
using UniPath.Models.ViewModels;

namespace UniPath.Controllers
{
    [Authorize]
    public class StudentController : Controller
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly ApplicationDbContext _context;

        public StudentController(
            UserManager<ApplicationUser> userManager,
            ApplicationDbContext context)
        {
            _userManager = userManager;
            _context = context;
        }

        // Available project roles
        private readonly List<string> _availableRoles = new()
        {
            "Frontend Developer",
            "Backend Developer",
            "Full Stack Developer",
            "UI/UX Designer",
            "AI / Data Specialist",
            "Documentation"
        };
public async Task<IActionResult> Dashboard()
        {
            var student = await _userManager.GetUserAsync(User);

            if (student == null)
                return Challenge();

            string majorName = "Not specified";

            if (student.MajorId.HasValue)
            {
                var major = await _context.Majors
                    .AsNoTracking()
                    .FirstOrDefaultAsync(m => m.Id == student.MajorId.Value);

                if (major != null)
                    majorName = major.Name;
            }

            // 1. ?????? / ?????? ????????
           var acceptedApp = await _context.InternshipApplications
    .AsNoTracking()
    .Where(a => a.StudentId == student.Id &&
                (a.Status == "Accepted" || a.Status == "Approved"))
    .OrderByDescending(a => a.AppliedAt)
    .Select(a => new
    {
        Title = a.Internship.Title,
        CompanyName = a.Internship.Company.Name,
        a.Status
    })
    .FirstOrDefaultAsync();

            // 2. ????? ??????? (???????? IDs ??? TeamMember ? Team ?? ???? navigation properties)
            var membership = await _context.TeamMembers
                .AsNoTracking()
                .Where(tm => tm.StudentId == student.Id && tm.Status == "Active")
                .OrderByDescending(tm => tm.JoinedAt)
                .FirstOrDefaultAsync();

            Team? team = null;
            string? projectTitle = null;
            var teamMembersNames = new List<string>();

            if (membership != null)
            {
                team = await _context.Teams
                    .AsNoTracking()
                    .FirstOrDefaultAsync(t => t.Id == membership.TeamId);

                if (team != null)
                {
                    var project = await _context.Projects
                        .AsNoTracking()
                        .FirstOrDefaultAsync(p => p.Id == team.ProjectId);

                    projectTitle = project?.Title;

                    var memberRows = await _context.TeamMembers
                        .AsNoTracking()
                        .Where(m => m.TeamId == team.Id && m.Status == "Active")
                        .ToListAsync();

                    var memberIds = memberRows.Select(m => m.StudentId).Distinct().ToList();

                    var usersMap = await _context.Users
                        .AsNoTracking()
                        .Where(u => memberIds.Contains(u.Id))
                        .ToDictionaryAsync(u => u.Id, u => u.FullName ?? u.Email ?? "Member");

                    teamMembersNames = memberRows
                        .Select(m =>
                        {
                            var name = usersMap.TryGetValue(m.StudentId, out var fullName)
                                ? fullName
                                : "Member";
                            return string.IsNullOrWhiteSpace(m.Role) ? name : $"{name} ({m.Role})";
                        })
                        .Distinct()
                        .ToList();
                }
            }

            // 3. ????? ???????? ????????
            var recInternshipsCount = await _context.InternshipRecommendations
                .AsNoTracking()
                .CountAsync(r => r.StudentId == student.Id);

            var recTeamsCount = await _context.TeamRecommendations
                .AsNoTracking()
                .CountAsync(r => r.StudentId == student.Id);

            var viewModel = new StudentDashboardViewModel
            {
                StudentName = string.IsNullOrWhiteSpace(student.FullName)
                    ? "Student"
                    : student.FullName,

                MajorName = majorName,
                CompletedHours = student.CompletedHours,
                GraduationYear = student.GraduationYear,

                HasTeam = team != null,
                TeamName = team?.Name,
                ProjectTitle = projectTitle,
                TeamMembers = teamMembersNames,

                HasAcceptedInternship = acceptedApp != null,
                AcceptedInternshipTitle = acceptedApp?.Title,
                AcceptedCompanyName = acceptedApp?.CompanyName,
                AcceptedStatus = acceptedApp?.Status,
                RecommendedTeammatesCount = recTeamsCount,
                RecommendedInternshipsCount = recInternshipsCount
            };

            return View(viewModel);
        }

        // GET: Student/Profile
        [HttpGet]
        public async Task<IActionResult> Profile()
        {
            var student = await _userManager.GetUserAsync(User);

            if (student == null)
                return Challenge();

            var viewModel = new StudentProfileViewModel
            {
                FullName = student.FullName ?? "",
                Email = student.Email ?? "",
                MajorId = student.MajorId,
                CompletedHours = student.CompletedHours,
                GraduationYear = student.GraduationYear,

                SelectedSkillIds = await _context.StudentSkills
                    .Where(x => x.StudentId == student.Id)
                    .Select(x => x.SkillId)
                    .ToListAsync(),

                SelectedInterestIds = await _context.StudentInterests
                    .Where(x => x.StudentId == student.Id)
                    .Select(x => x.InterestId)
                    .ToListAsync(),

                SelectedRoles = await _context.StudentRolePreferences
                    .Where(x => x.StudentId == student.Id)
                    .Select(x => x.PreferredRole)
                    .ToListAsync()
            };

            var firstSkill = await _context.StudentSkills
                .Where(x => x.StudentId == student.Id)
                .Select(x => x.Level)
                .FirstOrDefaultAsync();

            viewModel.SkillLevel = firstSkill ?? "Beginner";

            await LoadProfileLists(viewModel);

            return View(viewModel);
        }

        // POST: Student/Profile
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Profile(StudentProfileViewModel model)
        {
            var student = await _userManager.GetUserAsync(User);

            if (student == null)
                return Challenge();

            if (string.IsNullOrWhiteSpace(model.FullName))
                ModelState.AddModelError(nameof(model.FullName), "Full name is required.");

            if (model.CompletedHours < 0)
                ModelState.AddModelError(nameof(model.CompletedHours), "Invalid completed hours.");

            if (model.GraduationYear < 2000 || model.GraduationYear > 2100)
                ModelState.AddModelError(nameof(model.GraduationYear), "Invalid graduation year.");

            // Verify selected major
            if (model.MajorId.HasValue)
            {
                bool majorExists = await _context.Majors
                    .AnyAsync(x => x.Id == model.MajorId.Value);

                if (!majorExists)
                    ModelState.AddModelError(nameof(model.MajorId), "Invalid major.");
            }

            // Only allow roles defined by the application
            model.SelectedRoles = (model.SelectedRoles ?? new List<string>())
                .Where(role => _availableRoles.Contains(role))
                .Distinct()
                .ToList();

            if (!ModelState.IsValid)
            {
                await LoadProfileLists(model);
                return View(model);
            }

            // Update basic student information
            student.FullName = model.FullName.Trim();
            student.MajorId = model.MajorId;
            student.CompletedHours = model.CompletedHours;
            student.GraduationYear = model.GraduationYear;

            var updateResult = await _userManager.UpdateAsync(student);

            if (!updateResult.Succeeded)
            {
                foreach (var error in updateResult.Errors)
                    ModelState.AddModelError("", error.Description);

                await LoadProfileLists(model);
                return View(model);
            }

            // Update skills
            var validSkillIds = await _context.Skills
                .Where(x => model.SelectedSkillIds.Contains(x.Id))
                .Select(x => x.Id)
                .ToListAsync();

            var oldSkills = await _context.StudentSkills
                .Where(x => x.StudentId == student.Id)
                .ToListAsync();

            _context.StudentSkills.RemoveRange(oldSkills);

            var newSkills = validSkillIds.Select(skillId =>
                new StudentSkill
                {
                    StudentId = student.Id,
                    SkillId = skillId,
                    Level = model.SkillLevel
                });

            await _context.StudentSkills.AddRangeAsync(newSkills);

            // Update interests
            var validInterestIds = await _context.Interests
                .Where(x => model.SelectedInterestIds.Contains(x.Id))
                .Select(x => x.Id)
                .ToListAsync();

            var oldInterests = await _context.StudentInterests
                .Where(x => x.StudentId == student.Id)
                .ToListAsync();

            _context.StudentInterests.RemoveRange(oldInterests);

            var newInterests = validInterestIds.Select(interestId =>
                new StudentInterest
                {
                    StudentId = student.Id,
                    InterestId = interestId
                });

            await _context.StudentInterests.AddRangeAsync(newInterests);

            // Update preferred roles
            var oldRoles = await _context.StudentRolePreferences
                .Where(x => x.StudentId == student.Id)
                .ToListAsync();

            _context.StudentRolePreferences.RemoveRange(oldRoles);

            var newRoles = model.SelectedRoles.Select(role =>
                new StudentRolePreference
                {
                    StudentId = student.Id,
                    PreferredRole = role
                });

            await _context.StudentRolePreferences.AddRangeAsync(newRoles);

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "Your profile has been updated successfully!";

            return RedirectToAction(nameof(Profile));
        }

        private async Task LoadProfileLists(StudentProfileViewModel model)
        {
            model.Majors = await _context.Majors
                .AsNoTracking()
                .OrderBy(x => x.Name)
                .Select(x => new SelectListItem
                {
                    Value = x.Id.ToString(),
                    Text = x.Name
                })
                .ToListAsync();

            model.Skills = await _context.Skills
                .AsNoTracking()
                .OrderBy(x => x.Name)
                .Select(x => new SelectListItem
                {
                    Value = x.Id.ToString(),
                    Text = x.Name
                })
                .ToListAsync();

            model.Interests = await _context.Interests
                .AsNoTracking()
                .OrderBy(x => x.Name)
                .Select(x => new SelectListItem
                {
                    Value = x.Id.ToString(),
                    Text = x.Name
                })
                .ToListAsync();

            model.AvailableRoles = _availableRoles;
        }

        // GET: Student/MyApplications
        [HttpGet]
        public async Task<IActionResult> MyApplications()
        {
            var student = await _userManager.GetUserAsync(User);

            if (student == null)
                return Challenge();

            var applications = await _context.InternshipApplications
                .AsNoTracking()
                .Where(a => a.StudentId == student.Id)
                .Include(a => a.Internship)
                    .ThenInclude(i => i.Company)
                .OrderByDescending(a => a.AppliedAt)
                .ToListAsync();

            return View(applications);
        }
    }
}
