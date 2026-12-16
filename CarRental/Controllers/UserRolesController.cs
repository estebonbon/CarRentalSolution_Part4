using CarRental.CustomControllers;
using CarRental.Data;
using CarRental.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CarRental.Controllers
{
    //Assigment says to only authorize security
    [Authorize(Roles = "Security")]
    public class UserRolesController : CognizantController
    {
        //Private instances
        private readonly ApplicationDbContext _context;

        private readonly UserManager<IdentityUser> _userManager; //Microsoft's tool for managing user accounts. Provided by ASP. NET Core

        //Use dependency injection

        public UserRolesController(ApplicationDbContext context, UserManager<IdentityUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }


        // Its a method that retireves users and sorths them by  username
        // GET: User
        public async Task<IActionResult> Index()
        {
            var users = await (from u in _context.Users
                               .OrderBy(u => u.UserName)
                               select new UserVM
                               {
                                   Id = u.Id,
                                   UserName = u.UserName ?? ""
                               }).ToListAsync(); //List of users

            foreach (var u in users)
            {
                var user = await _userManager.FindByIdAsync(u.Id);
                if (user != null)
                {
                    u.UserRoles = (List<string>)await _userManager.GetRolesAsync(user); //Returns a list of strings
                    //Note: we needed the explicit cast above because GetRolesAsync() returns an IList<string>
                }
            }; //Retrieves the corresponding roles
            return View(users);
        }

        // GET: Users/Edit/5
        public async Task<IActionResult> Edit(string id) //Retrieves the user and prepares the role assignments
        {
            if (id == null)
            {
                return new BadRequestResult();
            }

            //Prevents a user from editing thier own account
            if (id == _userManager.GetUserId(User))
            {
                return Forbid();
            }
            var _user = await _userManager.FindByIdAsync(id);//IdentityRole
            if (_user == null)
            {
                return NotFound();
            }
            UserVM user = new UserVM //Once the user is found we can create a new instance of the UserVm
            {
                Id = _user.Id,
                UserName = _user.UserName ?? "",
                UserRoles = (List<string>)await _userManager.GetRolesAsync(_user)
            };
            PopulateAssignedRoleData(user);
            return View(user); //Passs the object to the view
        }

        // POST: Users/Edit/5 when the admin submits the edit form
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(string Id, string[] selectedRoles)
        {
            //Prevents a user from editing thier own account
            if (Id == _userManager.GetUserId(User))
            {
                return Forbid();
            }
            var _user = await _userManager.FindByIdAsync(Id);//IdentityRole
            if (_user == null) return View(); // Quick null check

            UserVM user = new UserVM
            {
                Id = _user.Id,
                UserName = _user.UserName ?? "",
                UserRoles = (List<string>)await _userManager.GetRolesAsync(_user)
            };
            try
            {
                await UpdateUserRoles(selectedRoles, user);
                return RedirectToAction("Index");
            }
            catch (Exception)
            {
                ModelState.AddModelError(string.Empty,
                                "Unable to save changes.");
            }
            PopulateAssignedRoleData(user);
            return View(user);
        }


        private void PopulateAssignedRoleData(UserVM user)
        {
            // Prepare checkboxes for all Roles
            var allRoles = _context.Roles;
            var currentRoles = user.UserRoles; //Retrieve all available roles from the database
            var viewModel = new List<RoleVM>(); //Initilize and empty list

            foreach (var r in allRoles)
            {
                var roleName = r.Name ?? string.Empty;

                viewModel.Add(new RoleVM
                {
                    RoleId = r.Id,
                    RoleName = roleName,
                    Assigned = currentRoles.Contains(roleName) //Conatians a method to check if the host user is going in, if the role is found the assigned will be true, this means that the checkbox will be checked
                });
            }

            ViewBag.Roles = viewModel; //Store this list of RoleVMs in a cute little bag called Roles
        }


        //Next method
        private async Task UpdateUserRoles(string[] selectedRoles, UserVM userToUpdate) //Selected roles is an array of strings, the user VM object
        {
            var UserRoles = userToUpdate.UserRoles;//Current roles user is in
            var _user = await _userManager.FindByIdAsync(userToUpdate.Id);//IdentityUser
            if (_user == null) return; // Quick null check, if they dont exists just leave the method

            if (selectedRoles == null) //When no checkboxes are selected
            {
                //No roles selected so just remove any currently assigned
                foreach (var r in UserRoles)
                {
                    await _userManager.RemoveFromRoleAsync(_user, r);
                }
            }
            else
            {
                //At least one role checked so loop through all the roles
                //and add or remove as required

                //We need to do this next line because foreach loops don't always work well
                //for data returned by EF when working async.  Pulling it into an IList<>
                //first means we can safely loop over the colleciton making async calls and avoid
                //the error 'New transaction is not allowed because there are other threads running in the session'
                IList<IdentityRole> allRoles = _context.Roles.ToList<IdentityRole>();

                foreach (var r in allRoles)
                {
                    var roleName = r.Name ?? string.Empty; // Null-safe
                    if (selectedRoles.Contains(roleName)) //Check whether the names exsits inside of the array
                    {
                        if (!UserRoles.Contains(roleName)) //Check if the user already belongs to that role
                        {
                            await _userManager.AddToRoleAsync(_user, roleName); //If not assigned then we assign it
                        }
                    }
                    else
                    {
                        if (UserRoles.Contains(roleName))
                        {
                            await _userManager.RemoveFromRoleAsync(_user, roleName);
                        }
                    }
                }
            }
        }

        protected override void Dispose(bool disposing) //Release resources the controller is no longer using
        {
            if (disposing)
            {
                _context.Dispose(); //dependcie variables
                _userManager.Dispose();
            }
            base.Dispose(disposing); //parent controller clean up
        }
    }
}
