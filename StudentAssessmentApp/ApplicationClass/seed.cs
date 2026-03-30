using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using StudentAssessmentApp.Data;
using StudentAssessmentApp.Models;

namespace Project_Articles.ApplicationClass
{
    public class seed
    {
        private StudentAssesmentDbContext _dbContext;
        private readonly RoleManager<ApplicationRole> _roleManager;
        private readonly UserManager<ApplicationUser> _userManager;

        public seed(StudentAssesmentDbContext _dbContext, RoleManager<ApplicationRole> _roleManager, UserManager<ApplicationUser> _userManager)
        {
            this._dbContext = _dbContext;
            this._roleManager = _roleManager;
            this._userManager = _userManager;
        }

        public async Task InsertDBAsync()
        {
            string[] Roles = new string[] { "Admin", "Student", "Advisor" };

            foreach (var Role in Roles)
            {
                if (!await _roleManager.RoleExistsAsync(Role))
                {
                    var applicationRole = new ApplicationRole
                    {
                        Name = Role,
                        NormalizedName = Role.ToUpper()
                    };
                    await _roleManager.CreateAsync(applicationRole);
                }
            }

            if (!await _dbContext.Users.AnyAsync(u => u.UserName == "admin@admin.com"))
            {
                var newUser = new ApplicationUser
                {
                    UserName = "admin@admin.com",
                    LastName = "Administrator",
                    FirstName = "Administrator",
                    Email = "abnite@gmail.com",
                };
                var result = await _userManager.CreateAsync(newUser, "P@$$Code1");
                if (result.Succeeded)
                    await _userManager.AddToRoleAsync(newUser, "Admin");
            }

            if (!await _dbContext.Users.AnyAsync(u => u.UserName == "absoftgh@gmail.com"))
            {
                var newUser = new ApplicationUser
                {
                    UserName = "absoftgh@gmail.com",
                    LastName = "Student",
                    FirstName = "Student",
                    Email = "absoftgh@gmail.com",
                };
                var result = await _userManager.CreateAsync(newUser, "P@$$Code1");
                if (result.Succeeded)
                    await _userManager.AddToRoleAsync(newUser, "Student");
            }

            if (!await _dbContext.Users.AnyAsync(u => u.UserName == "quarshie86@yahoo.com"))
            {
                var newUser = new ApplicationUser
                {
                    UserName = "quarshie86@yahoo.com",
                    LastName = "Abraham",
                    FirstName = "Quarshie",
                    Email = "quarshie86@yahoo.com",
                };
                var result = await _userManager.CreateAsync(newUser, "Kingpuma@@1");
                if (result.Succeeded)
                    await _userManager.AddToRoleAsync(newUser, "Admin");
            }
        }
    }
}
