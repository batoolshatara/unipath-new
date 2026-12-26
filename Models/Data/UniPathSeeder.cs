using Microsoft.EntityFrameworkCore;
using UniPath.Models;

namespace UniPath.Data
{
    public static class UniPathSeeder
    {
        public static async Task SeedAsync(IServiceProvider services)
        {
            using var scope = services.CreateScope();
            var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

            await context.Database.MigrateAsync();

            // 1. التخصصات (Majors)
            if (!await context.Majors.AnyAsync())
            {
                context.Majors.AddRange(
                    new Major { Name = "Computer Science" },
                    new Major { Name = "Software Engineering" },
                    new Major { Name = "Computer Information Systems" }
                );
                await context.SaveChangesAsync();
            }

            // 2. المهارات (Skills)
            if (!await context.Skills.AnyAsync())
            {
                context.Skills.AddRange(
                    new Skill { Name = "C#" },
                    new Skill { Name = "ASP.NET Core MVC" },
                    new Skill { Name = "SQL Server" },
                    new Skill { Name = "OpenAI API" },
                    new Skill { Name = "React" },
                    new Skill { Name = "Python" }
                );
                await context.SaveChangesAsync();
            }

            // 3. الاهتمامات (Interests)
            if (!await context.Interests.AnyAsync())
            {
                context.Interests.AddRange(
                    new Interest { Name = "Artificial Intelligence" },
                    new Interest { Name = "Web Development" },
                    new Interest { Name = "Backend & Cloud" },
                    new Interest { Name = "UI/UX & Frontend" }
                );
                await context.SaveChangesAsync();
            }

            // 4. الشركات وفرص التدريب (Companies & Internships) — تعديل هنا فقط
            async Task<Company> EnsureCompanyAsync(string name, string location, string website)
            {
                var existing = await context.Companies.FirstOrDefaultAsync(c => c.Name == name);
                if (existing != null) return existing;

                var company = new Company { Name = name, Location = location, Website = website };
                context.Companies.Add(company);
                await context.SaveChangesAsync();
                return company;
            }

            var c1 = await EnsureCompanyAsync("TechWave Jordan", "Amman", "https://techwave.example.com");
            var c2 = await EnsureCompanyAsync("NextGen AI Labs", "Amman / Hybrid", "https://nextgenai.example.com");
            var c3 = await EnsureCompanyAsync("JordanDev Hub", "Amman", "https://jordandev.example.com");
            var c4 = await EnsureCompanyAsync("SmartMind AI", "Hybrid", "https://smartmind.example.com");
            var c5 = await EnsureCompanyAsync("AmmanSoft Solutions", "Amman", "https://ammansoft.example.com");
            var c6 = await EnsureCompanyAsync("NovaWeb Labs", "Remote", "https://novaweb.example.com");

            async Task<Internship> EnsureInternshipAsync(Company company, string title, string description, string location, int days)
            {
                var existing = await context.Internships.FirstOrDefaultAsync(i => i.Title == title);
                if (existing != null) return existing;

                var internship = new Internship
                {
                    CompanyId = company.Id,
                    Title = title,
                    Description = description,
                    Location = location,
                    Deadline = DateTime.UtcNow.AddDays(days),
                    Status = "Open",
                    CreatedAt = DateTime.UtcNow
                };
                context.Internships.Add(internship);
                await context.SaveChangesAsync();
                return internship;
            }

            var intern1 = await EnsureInternshipAsync(c1, "ASP.NET Core Backend Intern",
                "Hands-on training in web application development and database integration using C# and SQL Server", "Amman", 30);
            var intern2 = await EnsureInternshipAsync(c2, "AI Integration Intern",
                "Building AI features and integrating language models into web systems", "Hybrid", 25);
            var intern3 = await EnsureInternshipAsync(c3, "Junior .NET API Developer Intern",
                "Develop and test RESTful web APIs using C# and ASP.NET Core MVC with SQL Server database integration.", "Amman", 30);
            var intern4 = await EnsureInternshipAsync(c4, "AI Chatbot & Prompt Engineering Intern",
                "Design prompts, evaluate LLM responses, and integrate OpenAI API features into customer support applications.", "Hybrid", 38);
            var intern5 = await EnsureInternshipAsync(c5, "Backend Systems & SQL Optimization Intern",
                "Maintain enterprise C# services, write stored procedures, and optimize SQL Server indexing and queries.", "Amman", 27);
            var intern6 = await EnsureInternshipAsync(c4, "Python Automation & AI Scripting Intern",
                "Build automation scripts in Python to process documents, call OpenAI APIs, and prepare structured JSON datasets.", "Remote", 42);
            var intern7 = await EnsureInternshipAsync(c6, "React & Modern Web Dashboard Intern",
                "Implement interactive dashboard views, reusable React components, and integrate backend JSON endpoints.", "Remote", 33);
            var intern8 = await EnsureInternshipAsync(c5, "Full-Stack Enterprise Web Intern",
                "Collaborate on internal web portals combining ASP.NET Core MVC backends, SQL Server databases, and React UIs.", "Hybrid", 36);

            var csharpSkill = await context.Skills.FirstOrDefaultAsync(s => s.Name == "C#");
            var aspNetSkill = await context.Skills.FirstOrDefaultAsync(s => s.Name == "ASP.NET Core MVC");
            var sqlSkill = await context.Skills.FirstOrDefaultAsync(s => s.Name == "SQL Server");
            var aiSkill = await context.Skills.FirstOrDefaultAsync(s => s.Name == "OpenAI API");
            var reactSkill = await context.Skills.FirstOrDefaultAsync(s => s.Name == "React");
            var pythonSkill = await context.Skills.FirstOrDefaultAsync(s => s.Name == "Python");

            async Task EnsureSkillAsync(Internship intern, Skill? skill, string level)
            {
                if (skill == null) return;
                var exists = await context.InternshipSkills.AnyAsync(x => x.InternshipId == intern.Id && x.SkillId == skill.Id);
                if (!exists)
                {
                    context.InternshipSkills.Add(new InternshipSkill
                    {
                        InternshipId = intern.Id,
                        SkillId = skill.Id,
                        RequiredLevel = level
                    });
                }
            }

            await EnsureSkillAsync(intern1, csharpSkill, "Intermediate");
            await EnsureSkillAsync(intern1, aspNetSkill, "Intermediate");
            await EnsureSkillAsync(intern1, sqlSkill, "Beginner");

            await EnsureSkillAsync(intern2, aiSkill, "Intermediate");
            await EnsureSkillAsync(intern2, csharpSkill, "Intermediate");

            await EnsureSkillAsync(intern3, csharpSkill, "Intermediate");
            await EnsureSkillAsync(intern3, aspNetSkill, "Intermediate");

            await EnsureSkillAsync(intern4, aiSkill, "Intermediate");
            await EnsureSkillAsync(intern4, pythonSkill, "Beginner");

            await EnsureSkillAsync(intern5, sqlSkill, "Intermediate");
            await EnsureSkillAsync(intern5, csharpSkill, "Intermediate");

            await EnsureSkillAsync(intern6, pythonSkill, "Intermediate");
            await EnsureSkillAsync(intern6, aiSkill, "Beginner");

            await EnsureSkillAsync(intern7, reactSkill, "Intermediate");

            await EnsureSkillAsync(intern8, aspNetSkill, "Intermediate");
            await EnsureSkillAsync(intern8, sqlSkill, "Beginner");
            await EnsureSkillAsync(intern8, reactSkill, "Beginner");

            await context.SaveChangesAsync();

            // 5. المشاريع والتيمات (Projects & Teams)
            if (!await context.Projects.AnyAsync())
            {
                var demoStudentId = "demo-student-001";

                var project1 = new Project
                {
                    Title = "UniPath Intelligent Platform",
                    Description = "منصة ذكية لمطابقة الطلاب بفرق التخرج وفرص التدريب",
                    CreatedByStudentId = demoStudentId
                };

                context.Projects.Add(project1);
                await context.SaveChangesAsync();

                if (!await context.Teams.AnyAsync())
                {
                    context.Teams.AddRange(
                        new Team
                        {
                            ProjectId = project1.Id,
                            Name = "UniPath Core Team",
                            Status = "Forming",
                            CreatedAt = DateTime.UtcNow
                        },
                        new Team
                        {
                            ProjectId = project1.Id,
                            Name = "AI Matching Squad",
                            Status = "Forming",
                            CreatedAt = DateTime.UtcNow
                        }
                    );
                    await context.SaveChangesAsync();
                }
            }
        }
    }
}