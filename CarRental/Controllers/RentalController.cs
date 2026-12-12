using CarRental.CustomControllers;
using CarRental.Data;
using CarRental.Models;
using CarRental.Utilities;
using CarRental.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

public class RentalController : ElephantController
{
    private readonly CarRentalContext _context;

    public RentalController(CarRentalContext context)
    {
        _context = context;
    }

    // GET: RENTAL
    [Authorize(Roles = "Admin, Staff, Supervisor")]
    public async Task<IActionResult> Index(string? SearchString, int? CustomerID, int? EmployeeID, int? VehicleID,
        string? RentalStatus, string? actionButton, int? page, int? pageSizeID,
        string sortDirection = "desc", string sortField = "Pickup Date")
    {
        //List of sort options.
        //NOTE: make sure this array has matching values to the column headings
        string[] sortOptions = new[] { "Rental #", "Pickup Date", "Return Date", "Customer", "Employee" };

        //Count the number of filters applied - start by assuming no filters
        ViewData["Filtering"] = "btn-outline-secondary";
        int numberFilters = 0;
        //Then in each "test" for filtering, add to the count of Filters applied

        PopulateFilterDropDownLists(RentalStatus);    //Data for Customer, Employee, Vehicle and Status Filter DDL

        //Start with Includes but make sure your expression returns an
        //IQueryable<Rental> so we can add filter and sort options later.
        var rentals = _context.Rentals
                            .Include(r => r.Customer)
                            .Include(r => r.Employee)
                            .Include(r => r.RentalVehicles
                                .OrderBy(rv => rv.Vehicle!.Make)
                                .ThenBy(rv => rv.Vehicle!.Model))
                                .ThenInclude(rv => rv.Vehicle)
                            .AsNoTracking();

        //Add as many filters as needed
        if (CustomerID.HasValue)
        {
            rentals = rentals.Where(r => r.CustomerID == CustomerID);
            numberFilters++;
        }
        if (EmployeeID.HasValue)
        {
            rentals = rentals.Where(r => r.EmployeeID == EmployeeID);
            numberFilters++;
        }
        if (VehicleID.HasValue)
        {
            rentals = rentals.Where(r => r.RentalVehicles.Any(rv => rv.VehicleID == VehicleID));
            numberFilters++;
        }
        if (RentalStatus == "In Use")
        {
            rentals = rentals.Where(r => r.ReturnDate == null);
            numberFilters++;
        }
        else if (RentalStatus == "Returned")
        {
            rentals = rentals.Where(r => r.ReturnDate != null);
            numberFilters++;
        }
        if (!String.IsNullOrEmpty(SearchString))
        {
            rentals = rentals.Where(r => r.RentalNumber.ToUpper().Contains(SearchString.ToUpper())
                                   || r.Customer!.LastName.ToUpper().Contains(SearchString.ToUpper())
                                   || r.Customer!.FirstName.ToUpper().Contains(SearchString.ToUpper()));
            numberFilters++;
        }

        //Give feedback about the state of the filters
        if (numberFilters != 0)
        {
            //Toggle the Open/Closed state of the collapse depending on if we are filtering
            ViewData["Filtering"] = " btn-danger";
            //Show how many filters have been applied
            ViewData["numberFilters"] = "(" + numberFilters.ToString()
                + " Filter" + (numberFilters > 1 ? "s" : "") + " Applied)";
            //Keep the Bootstrap collapse open
            ViewData["ShowFilter"] = " show";
        }

        //Before we sort, see if we have called for a change of filtering or sorting
        if (!String.IsNullOrEmpty(actionButton)) //Form Submitted!
        {
            page = 1;//Reset page to start

            if (sortOptions.Contains(actionButton))//Change of sort is requested
            {
                if (actionButton == sortField) //Reverse order on same field
                {
                    sortDirection = sortDirection == "asc" ? "desc" : "asc";
                }
                sortField = actionButton;//Sort by the button clicked
            }
        }
        if (sortField == "Rental #")
        {
            if (sortDirection == "asc")
            {
                rentals = rentals
                    .OrderBy(r => r.RentalNumber);
            }
            else
            {
                rentals = rentals
                    .OrderByDescending(r => r.RentalNumber);
            }
        }
        else if (sortField == "Return Date")
        {
            if (sortDirection == "asc")
            {
                rentals = rentals
                    .OrderBy(r => r.ReturnDate)
                    .ThenBy(r => r.RentalNumber);
            }
            else
            {
                rentals = rentals
                    .OrderByDescending(r => r.ReturnDate)
                    .ThenBy(r => r.RentalNumber);
            }
        }
        else if (sortField == "Customer")
        {
            if (sortDirection == "asc")
            {
                rentals = rentals
                    .OrderBy(r => r.Customer!.LastName)
                    .ThenBy(r => r.Customer!.FirstName);
            }
            else
            {
                rentals = rentals
                    .OrderByDescending(r => r.Customer!.LastName)
                    .ThenByDescending(r => r.Customer!.FirstName);
            }
        }
        else if (sortField == "Employee")
        {
            if (sortDirection == "asc")
            {
                rentals = rentals
                    .OrderBy(r => r.Employee!.LastName)
                    .ThenBy(r => r.Employee!.FirstName);
            }
            else
            {
                rentals = rentals
                    .OrderByDescending(r => r.Employee!.LastName)
                    .ThenByDescending(r => r.Employee!.FirstName);
            }
        }
        else //Sorting by Pickup Date
        {
            if (sortDirection == "asc")
            {
                rentals = rentals
                    .OrderBy(r => r.PickupDate)
                    .ThenBy(r => r.RentalNumber);
            }
            else
            {
                rentals = rentals
                    .OrderByDescending(r => r.PickupDate)
                    .ThenBy(r => r.RentalNumber);
            }
        }

        //Set sort for next time
        ViewData["sortField"] = sortField;
        ViewData["sortDirection"] = sortDirection;

        //Handle Paging
        int pageSize = PageSizeHelper.SetPageSize(HttpContext, pageSizeID, ControllerName());
        ViewData["pageSizeID"] = PageSizeHelper.PageSizeList(pageSize);
        var pagedData = await PaginatedList<Rental>.CreateAsync(rentals.AsNoTracking(), page ?? 1, pageSize);

        return View(pagedData);
    }

    // GET: RENTAL/Details/5
    [Authorize(Roles = "Admin, Staff, Supervisor")]
    public async Task<IActionResult> Details(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var rental = await _context.Rentals
            .Include(r => r.Customer)
            .Include(r => r.Employee)
            .Include(r => r.RentalVehicles
                .OrderBy(rv => rv.Vehicle.Make)
                    .ThenBy(rv => rv.Vehicle.Model))
                .ThenInclude(rv => rv.Vehicle)
            .AsNoTracking()
            .FirstOrDefaultAsync(m => m.ID == id);

        if (rental == null)
        {
            return NotFound();
        }

        return View(rental);
    }


    // GET: RENTAL/Create
    [Authorize(Roles = "Admin, Staff, Supervisor")]
    public async Task<IActionResult> Create()
    {
        //Start with a default date so the date input is not blank (0001-01-01)
        //and a random Rental # so the user does not have to make one up
        Rental rental = new Rental
        {
            RentalNumber = "RN-" + Random.Shared.Next(10000, 100000),
            PickupDate = DateTime.Today
        };
        await PopulateAssignedVehicleDataAsync(rental);
        PopulateDropDownLists();
        return View(rental);
    }


    // POST: RENTAL/Create
    // To protect from overposting attacks, enable the specific properties you want to bind to.
    // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Admin, Staff, Supervisor")]
    public async Task<IActionResult> Create([Bind("ID,RentalNumber,PickupDate,ReturnDate,CustomerID,EmployeeID")] Rental rental, string[] selectedOptions)
    {
        try
        {
            //Add the selected Vehicles
            await UpdateRentalVehiclesAsync(selectedOptions, rental);

            if (ModelState.IsValid)
            {
                _context.Add(rental);
                await _context.SaveChangesAsync();
                var returnUrl = ViewData["returnURL"]?.ToString();
                if (string.IsNullOrEmpty(returnUrl))
                {
                    return RedirectToAction(nameof(Index));
                }
                return Redirect(returnUrl);
            }
        }
        catch (RetryLimitExceededException /* dex */)//This is a Transaction in the Database!
        {
            ModelState.AddModelError("", "Unable to save changes after multiple attempts. " +
                "Try again, and if the problem persists, see your system administrator.");
        }
        catch (DbUpdateException dex)
        {
            if (dex.GetBaseException().Message.Contains("UNIQUE constraint failed: Rentals.RentalNumber"))
            {
                ModelState.AddModelError("RentalNumber", "Unable to save changes. Remember, you cannot have duplicate Rental numbers.");
            }
            else
            {
                ModelState.AddModelError("", "Unable to save changes. Try again, and if the problem persists see your system administrator.");
            }
        }

        //Validation Error so give the user another chance.
        await PopulateAssignedVehicleDataAsync(rental);
        PopulateDropDownLists(rental);
        return View(rental);
    }

    // GET: RENTAL/Edit/5
    [Authorize(Roles = "Admin, Staff, Supervisor")]
    public async Task<IActionResult> Edit(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var rental = await _context.Rentals
            .Include(r => r.RentalVehicles)
                .ThenInclude(rv => rv.Vehicle)
            .FirstOrDefaultAsync(m => m.ID == id);

        if (rental == null)
        {
            return NotFound();
        }

        await PopulateAssignedVehicleDataAsync(rental);
        PopulateDropDownLists(rental);
        return View(rental);
    }

    // POST: RENTAL/Edit/5
    // To protect from overposting attacks, enable the specific properties you want to bind to.
    // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Admin, Staff, Supervisor")]
    public async Task<IActionResult> Edit(int id, string[] selectedOptions)
    {
        //Go get the rental to update
        var rentalToUpdate = await _context.Rentals
            .Include(r => r.RentalVehicles)
                .ThenInclude(rv => rv.Vehicle)
            .FirstOrDefaultAsync(m => m.ID == id);

        //Check that you got it or exit with a not found error
        if (rentalToUpdate == null)
        {
            return NotFound();
        }

        //Update the Vehicles on the Rental
        await UpdateRentalVehiclesAsync(selectedOptions, rentalToUpdate);

        //Try updating it with the values posted
        if (await TryUpdateModelAsync<Rental>(rentalToUpdate, "", r => r.PickupDate, r => r.ReturnDate, r => r.CustomerID, r => r.EmployeeID))
        {
            try
            {
                await _context.SaveChangesAsync();
                var returnUrl = ViewData["returnURL"]?.ToString();
                if (string.IsNullOrEmpty(returnUrl))
                {
                    return RedirectToAction(nameof(Index));
                }
                return Redirect(returnUrl);
            }
            catch (RetryLimitExceededException /* dex */)
            {
                ModelState.AddModelError("", "Unable to save changes after multiple attempts. " +
                    "Try again, and if the problem persists, see your system administrator.");
            }
            catch (DbUpdateConcurrencyException)
            {
                if (!RentalExists(rentalToUpdate.ID))
                {
                    ModelState.AddModelError("", "Unable to save changes. The Rental was deleted by another user.");
                }
                else
                {
                    ModelState.AddModelError("", "Unable to save changes. The Rental was changed by another user. " +
                        "Go back to the list and try again.");
                }
            }
            catch (DbUpdateException dex)
            {
                if (dex.GetBaseException().Message.Contains("UNIQUE constraint failed: Rentals.RentalNumber"))
                {
                    ModelState.AddModelError("RentalNumber", "Unable to save changes. Remember, you cannot have duplicate Rental numbers.");
                }
                else
                {
                    ModelState.AddModelError("", "Unable to save changes. Try again, and if the problem persists see your system administrator.");
                }
            }
        }

        //Validation Error so give the user another chance.
        await PopulateAssignedVehicleDataAsync(rentalToUpdate);
        PopulateDropDownLists(rentalToUpdate);
        return View(rentalToUpdate);
    }

    // GET: RENTAL/Delete/5
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Delete(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var rental = await _context.Rentals
            .Include(r => r.Customer)
            .Include(r => r.Employee)
            .Include(r => r.RentalVehicles
                .OrderBy(rv => rv.Vehicle.Make)
                    .ThenBy(rv => rv.Vehicle.Model))
                .ThenInclude(rv => rv.Vehicle)
            .AsNoTracking()
            .FirstOrDefaultAsync(m => m.ID == id);

        if (rental == null)
        {
            return NotFound();
        }

        return View(rental);
    }

    // POST: RENTAL/Delete/5
    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> DeleteConfirmed(int? id)
    {
        var rental = await _context.Rentals
            .Include(r => r.Customer)
            .Include(r => r.Employee)
            .Include(r => r.RentalVehicles
                .OrderBy(rv => rv.Vehicle.Make)
                    .ThenBy(rv => rv.Vehicle.Model))
                .ThenInclude(rv => rv.Vehicle)
            .FirstOrDefaultAsync(m => m.ID == id);

        if (rental == null)
        {
            return NotFound();
        }

        try
        {
            //Note: Cascade Delete removes the Rental's RentalVehicle records
            _context.Rentals.Remove(rental);
            await _context.SaveChangesAsync();
            var returnUrl = ViewData["returnURL"]?.ToString();
            if (string.IsNullOrEmpty(returnUrl))
            {
                return RedirectToAction(nameof(Index));
            }
            return Redirect(returnUrl);
        }
        catch (DbUpdateException)
        {
            //Note: there is really no reason a delete should fail if you can "talk" to the database.
            ModelState.AddModelError("", "Unable to delete record. Try again, and if the problem persists see your system administrator.");
        }
        return View(rental);
    }

    // Populates the Customer and Employee dropdowns and selects the rental's current values when editing.
    private void PopulateDropDownLists(Rental? rental = null)
    {
        ViewData["CustomerID"] = CustomerSelectList(rental?.CustomerID);
        ViewData["EmployeeID"] = EmployeeSelectList(rental?.EmployeeID);
    }

    //Create methods that return each SelectList separately
    //and one method to put them all into ViewData.
    private SelectList CustomerSelectList(int? selectedId)
    {
        return new SelectList(_context.Customers
            .OrderBy(c => c.LastName)
            .ThenBy(c => c.FirstName), "ID", "Summary", selectedId);
    }

    private SelectList EmployeeSelectList(int? selectedId)
    {
        //Only Active Employees can be assigned, but keep the current Employee
        //in the list when editing an older Rental
        return new SelectList(_context.Employees
            .Where(e => e.IsActive || e.ID == selectedId)
            .OrderBy(e => e.LastName)
            .ThenBy(e => e.FirstName), "ID", "Summary", selectedId);
    }

    /// <summary>
    /// Prepares the two MultiSelectLists for the listboxes:
    /// Vehicles already on the Rental (Selected) and all other Vehicles (Available).
    /// Vehicles are shown by Year, Make and Model with the License Plate,
    /// sorted by Make, then Model, then License Plate.
    /// </summary>
    /// <param name="rental">The Rental entity with included RentalVehicles</param>
    private async Task PopulateAssignedVehicleDataAsync(Rental rental)
    {
        var allVehicles = await _context.Vehicles
            .OrderBy(v => v.Make)
            .ThenBy(v => v.Model)
            .ThenBy(v => v.LicensePlate)
            .ToListAsync();

        var assignedVehicleIds = new HashSet<int>(
            rental.RentalVehicles?.Select(rv => rv.VehicleID) ?? Enumerable.Empty<int>()
        );

        var selected = new List<ListOptionVM>();
        var available = new List<ListOptionVM>();

        foreach (var vehicle in allVehicles)
        {
            var option = new ListOptionVM
            {
                ID = vehicle.ID,
                DisplayText = vehicle.Summary + " (" + vehicle.LicensePlate + ")"
            };

            if (assignedVehicleIds.Contains(vehicle.ID))
            {
                selected.Add(option);
            }
            else
            {
                available.Add(option);
            }
        }

        ViewData["selOpts"] = new MultiSelectList(selected, "ID", "DisplayText");
        ViewData["availOpts"] = new MultiSelectList(available, "ID", "DisplayText");
    }

    /// <summary>
    /// Updates the RentalVehicles for a Rental to match the Selected listbox.
    /// </summary>
    /// <param name="selectedOptions">IDs of the selected Vehicles</param>
    /// <param name="rentalToUpdate">The Rental entity to update</param>
    private async Task UpdateRentalVehiclesAsync(string[] selectedOptions, Rental rentalToUpdate)
    {
        if (selectedOptions == null || selectedOptions.Length == 0)
        {
            //A Rental must include at least one Vehicle
            ModelState.AddModelError("", "You must select at least one Vehicle for the Rental.");
            return;
        }

        var selectedIds = selectedOptions.Select(int.Parse).ToHashSet();
        var currentIds = rentalToUpdate.RentalVehicles.Select(rv => rv.VehicleID).ToHashSet();

        var allVehicles = await _context.Vehicles.ToListAsync();

        foreach (var vehicle in allVehicles)
        {
            var vehicleId = vehicle.ID;
            var isSelected = selectedIds.Contains(vehicleId);
            var isCurrentlyAssigned = currentIds.Contains(vehicleId);

            if (isSelected && !isCurrentlyAssigned)
            {
                rentalToUpdate.RentalVehicles.Add(new RentalVehicle
                {
                    VehicleID = vehicleId,
                    RentalID = rentalToUpdate.ID
                });
            }

            if (!isSelected && isCurrentlyAssigned)
            {
                var vehicleToRemove = rentalToUpdate.RentalVehicles.FirstOrDefault(rv => rv.VehicleID == vehicleId);

                if (vehicleToRemove != null)
                {
                    _context.RentalVehicles.Remove(vehicleToRemove);
                    //Also take it out of the collection so the listboxes are correct
                    //if the View has to be shown again because of a validation error
                    rentalToUpdate.RentalVehicles.Remove(vehicleToRemove);
                }
            }
        }
    }

    // Populates the Customer, Employee, Vehicle and Status dropdowns used to filter the Index.
    private void PopulateFilterDropDownLists(string? rentalStatus = null)
    {
        ViewData["CustomerID"] = CustomerSelectList(null);

        //Show all Employees (Active and Inactive) so older Rentals can still be found
        ViewData["EmployeeID"] = new SelectList(_context.Employees
            .OrderBy(e => e.LastName)
            .ThenBy(e => e.FirstName), "ID", "Summary");

        var vehicles = _context.Vehicles
            .OrderBy(v => v.Make)
            .ThenBy(v => v.Model)
            .ThenBy(v => v.LicensePlate)
            .ToList()
            .Select(v => new { v.ID, DisplayText = v.Summary + " (" + v.LicensePlate + ")" });

        ViewData["VehicleID"] = new SelectList(vehicles, "ID", "DisplayText");
        ViewData["RentalStatus"] = new SelectList(new[] { "In Use", "Returned" }, rentalStatus);
    }

    private bool RentalExists(int? id)
    {
        return _context.Rentals.Any(e => e.ID == id);
    }
}
