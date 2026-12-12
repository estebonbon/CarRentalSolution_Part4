using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using System.Diagnostics;

namespace CarRental.Data
{
    public static class ApplicationDbInitializer
    {
        public static async void Initialize(IServiceProvider serviceProvider,
            bool UseMigrations = true, bool SeedSampleData = true)
        {
            #region Prepare the Database

            // Apply migrations to create or update the Identity tables:
            // AspNetUsers - stores users
            // AspNetRoles - stores roles
            // AspNetUserRoles - connects users to roles

            if (UseMigrations)
            {
                using (var context = new ApplicationDbContext(
                    serviceProvider.GetRequiredService<DbContextOptions<ApplicationDbContext>>()))
                {
                    try
                    {
                        context.Database.Migrate();
                    }
                    catch (Exception ex)
                    {
                        Debug.WriteLine(ex.GetBaseException().Message);
                    }
                }
            }

            #endregion

            #region Seed Sample Data

            if (SeedSampleData)
            {
                // Create Roles
                // RoleManager is used to create, retrieve, and manage roles.
                using (var roleManager = serviceProvider.GetRequiredService<RoleManager<IdentityRole>>())
                {
                    try
                    {
                        string[] roleNames = { "Admin", "Security", "Supervisor", "Staff" };

                        IdentityResult roleResult;

                        foreach (var roleName in roleNames)
                        {
                            // Check if the role already exists
                            var roleExist = await roleManager.RoleExistsAsync(roleName);

                            // Create the role if it does not exist
                            if (!roleExist)
                            {
                                roleResult = await roleManager.CreateAsync(new IdentityRole(roleName));
                            }
                        }
                    }
                    catch (Exception ex)
                    {
                        Debug.WriteLine(ex.GetBaseException().Message);
                    }
                }

                // Create Users (next section)
                using (var userManager = serviceProvider.GetRequiredService<UserManager<IdentityUser>>())
                {
                    try
                    {
                        string defaultPassword = "Pa55w@rd"; //define default password for the users

                        if (userManager.FindByEmailAsync("admin@outlook.com").Result == null)
                        {
                            IdentityUser user = new IdentityUser
                            {
                                UserName = "admin@outlook.com",
                                Email = "admin@outlook.com",
                                EmailConfirmed = true
                            };

                            IdentityResult result = userManager.CreateAsync(user, defaultPassword).Result; //Passig the user and password to create the user

                            if (result.Succeeded) //Did it work
                            {
                                userManager.AddToRoleAsync(user, "Admin").Wait(); //assing the user to the admin role
                                userManager.AddToRoleAsync(user, "Security").Wait(); //assing the user to the supervisor role
                            }

                        }

                        if (userManager.FindByEmailAsync("security@outlook.com").Result == null)
                        {
                            IdentityUser user = new IdentityUser
                            {
                                UserName = "security@outlook.com",
                                Email = "security@outlook.com",
                                EmailConfirmed = true
                            };

                            IdentityResult result = userManager.CreateAsync(user, defaultPassword).Result;

                            if (result.Succeeded)
                            {
                                userManager.AddToRoleAsync(user, "Security").Wait();
                            }
                        }

                        if (userManager.FindByEmailAsync("supervisor@outlook.com").Result == null)
                        {
                            IdentityUser user = new IdentityUser
                            {
                                UserName = "supervisor@outlook.com",
                                Email = "supervisor@outlook.com",
                                EmailConfirmed = true
                            };

                            IdentityResult result = userManager.CreateAsync(user, defaultPassword).Result;

                            if (result.Succeeded)
                            {
                                userManager.AddToRoleAsync(user, "Supervisor").Wait();
                            }
                        }

                        if (userManager.FindByEmailAsync("staff@outlook.com").Result == null)
                        {
                            IdentityUser user = new IdentityUser
                            {
                                UserName = "staff@outlook.com",
                                Email = "staff@outlook.com",
                                EmailConfirmed = true
                            };

                            IdentityResult result = userManager.CreateAsync(user, defaultPassword).Result;

                            //Not in any role
                            if (result.Succeeded)
                            {
                                userManager.AddToRoleAsync(user, "Staff").Wait();
                            }
                        }

                        // Create a regular user without any roles
                        if (userManager.FindByEmailAsync("user@outlook.com").Result == null)
                        {
                            IdentityUser user = new IdentityUser
                            {
                                UserName = "user@outlook.com",
                                Email = "user@outlook.com",
                                EmailConfirmed = true
                            };

                            IdentityResult result = userManager.CreateAsync(user, defaultPassword).Result;

                            // Not assigned to any role
                        }
                    }
                    catch (Exception ex)
                    {
                        Debug.WriteLine(ex.GetBaseException().Message);
                    }
                }
            }

        }

            #endregion
    }
    
}