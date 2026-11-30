
using CarRental.CustomControllers;
using CarRental.Data;
using CarRental.Models;
using CarRental.Utilities;
using CarRental.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

public class VehicleController : ElephantController
{
    private readonly CarRentalContext _context;

    public VehicleController(CarRentalContext context)
    {
        _context = context;
    }

    // GET: VEHICLES
    public async Task<IActionResult> Index(string? SearchString, string? Make, string? VehicleModel, int? Year,
            string? actionButton, int? page, int? pageSizeID, string sortDirection = "asc", string sortField = "Vehicle")
    {
        //List of sort options.
        //NOTE: make sure this array has matching values to the column headings
        string[] sortOptions = new[] { "Vehicle", "Year", "Daily Rate" };

        //Count the number of filters applied - start by assuming no filters
        ViewData["Filtering"] = "btn-outline-secondary";
        int numberFilters = 0;
        //Then in each "test" for filtering, add to the count of Filters applied

        PopulateFilterDropDownLists();    //Data for Make, Model and Year Filter DDL

        //Start with Includes but make sure your expression returns an
        //IQueryable<Vehicle> so we can add filter and sort options later.
        var vehicles = _context.Vehicles
            .Include(v => v.VehicleLocations)
                .ThenInclude(vl => vl.Location)
            .AsNoTracking();

        //Add as many filters as needed
        if (!String.IsNullOrEmpty(Make))
        {
            vehicles = vehicles.Where(v => v.Make == Make);
            numberFilters++;
        }
        if (!String.IsNullOrEmpty(VehicleModel))
        {
            vehicles = vehicles.Where(v => v.Model == VehicleModel);
            numberFilters++;
        }
        if (Year.HasValue)
        {
            vehicles = vehicles.Where(v => v.Year == Year);
            numberFilters++;
        }
        if (!String.IsNullOrEmpty(SearchString))
        {
            vehicles = vehicles.Where(v => v.LicensePlate.ToUpper().Contains(SearchString.ToUpper()));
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
        if (sortField == "Year")
        {
            if (sortDirection == "asc")
            {
                vehicles = vehicles
                    .OrderBy(v => v.Year)
                    .ThenBy(v => v.Make)
                    .ThenBy(v => v.Model);
            }
            else
            {
                vehicles = vehicles
                    .OrderByDescending(v => v.Year)
                    .ThenBy(v => v.Make)
                    .ThenBy(v => v.Model);
            }
        }
        else if (sortField == "Daily Rate")
        {
            if (sortDirection == "asc")
            {
                vehicles = vehicles
                    .OrderBy(v => v.DailyRate)
                    .ThenBy(v => v.Make)
                    .ThenBy(v => v.Model);
            }
            else
            {
                vehicles = vehicles
                    .OrderByDescending(v => v.DailyRate)
                    .ThenBy(v => v.Make)
                    .ThenBy(v => v.Model);
            }
        }
        else //Sorting by Vehicle (Make, then Model)
        {
            if (sortDirection == "asc")
            {
                vehicles = vehicles
                    .OrderBy(v => v.Make)
                    .ThenBy(v => v.Model);
            }
            else
            {
                vehicles = vehicles
                    .OrderByDescending(v => v.Make)
                    .ThenByDescending(v => v.Model);
            }
        }

        //Set sort for next time
        ViewData["sortField"] = sortField;
        ViewData["sortDirection"] = sortDirection;

        //Handle Paging
        int pageSize = PageSizeHelper.SetPageSize(HttpContext, pageSizeID, ControllerName());
        ViewData["pageSizeID"] = PageSizeHelper.PageSizeList(pageSize);
        var pagedData = await PaginatedList<Vehicle>.CreateAsync(vehicles.AsNoTracking(), page ?? 1, pageSize);

        return View(pagedData);
    }

    // GET: VEHICLES/Details/5
    public async Task<IActionResult> Details(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var vehicle = await _context.Vehicles
            .Include(v => v.VehicleLocations)
                .ThenInclude(vl => vl.Location)
            .Include(v => v.RentalVehicles
                .OrderByDescending(rv => rv.Rental.PickupDate))
                .ThenInclude(rv => rv.Rental)
                .ThenInclude(r => r.Customer)
            .AsNoTracking()
            .FirstOrDefaultAsync(m => m.ID == id);

        if (vehicle == null)
        {
            return NotFound();
        }

        return View(vehicle);
    }

    // GET: VEHICLES/Create
    public IActionResult Create()
    {
        Vehicle vehicle = new Vehicle
        {
            Year = 2026,
            DailyRate = 50.00
        };
        PopulateAssignedLocationData(vehicle);
        return View(vehicle);
    }

    // POST: VEHICLES/Create
    // To protect from overposting attacks, enable the specific properties you want to bind to.
    // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("ID,Make,Model,Year,LicensePlate,DailyRate")] Vehicle vehicle, string[] selectedOptions)
    {
        try
        {
            //Add the selected Locations
            if (selectedOptions != null)
            {
                foreach (var location in selectedOptions)
                {
                    var locationToAdd = new VehicleLocation { VehicleID = vehicle.ID, LocationID = int.Parse(location) };
                    vehicle.VehicleLocations.Add(locationToAdd);
                }
            }

            if (ModelState.IsValid)
            {
                _context.Add(vehicle);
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
            if (dex.GetBaseException().Message.Contains("UNIQUE constraint failed: Vehicles.LicensePlate"))
            {
                ModelState.AddModelError("LicensePlate", "Unable to save changes. Remember, you cannot have duplicate License Plates.");
            }
            else
            {
                ModelState.AddModelError("", "Unable to save changes. Try again, and if the problem persists see your system administrator.");
            }
        }

        PopulateAssignedLocationData(vehicle);
        return View(vehicle);
    }

    // GET: VEHICLES/Edit/5
    public async Task<IActionResult> Edit(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var vehicle = await _context.Vehicles
            .Include(v => v.VehicleLocations)
                .ThenInclude(vl => vl.Location)
            .FirstOrDefaultAsync(m => m.ID == id);

        if (vehicle == null)
        {
            return NotFound();
        }

        PopulateAssignedLocationData(vehicle);
        return View(vehicle);
    }

    // POST: VEHICLES/Edit/5
    // To protect from overposting attacks, enable the specific properties you want to bind to.
    // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, string[] selectedOptions)
    {
        //Go get the vehicle to update
        var vehicleToUpdate = await _context.Vehicles
            .Include(v => v.VehicleLocations)
                .ThenInclude(vl => vl.Location)
            .FirstOrDefaultAsync(m => m.ID == id);

        //Check that you got it or exit with a not found error
        if (vehicleToUpdate == null)
        {
            return NotFound();
        }

        //Update the Locations where the Vehicle is available
        UpdateVehicleLocations(selectedOptions, vehicleToUpdate);

        //Try updating it with the values posted
        if (await TryUpdateModelAsync<Vehicle>(vehicleToUpdate, "",
            v => v.Make, v => v.Model, v => v.Year, v => v.LicensePlate, v => v.DailyRate))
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
            catch (DbUpdateConcurrencyException)
            {
                if (!VehicleExists(vehicleToUpdate.ID))
                {
                    ModelState.AddModelError("", "Unable to save changes. The Vehicle was deleted by another user.");
                }
                else
                {
                    ModelState.AddModelError("", "Unable to save changes. The Vehicle was changed by another user. " +
                        "Go back to the list and try again.");
                }
            }
            catch (RetryLimitExceededException /* dex */)
            {
                ModelState.AddModelError("", "Unable to save changes after multiple attempts. " +
                    "Try again, and if the problem persists, see your system administrator.");
            }
            catch (DbUpdateException dex)
            {
                if (dex.GetBaseException().Message.Contains("UNIQUE constraint failed: Vehicles.LicensePlate"))
                {
                    ModelState.AddModelError("LicensePlate", "Unable to save changes. Remember, you cannot have duplicate License Plates.");
                }
                else
                {
                    ModelState.AddModelError("", "Unable to save changes. Try again, and if the problem persists see your system administrator.");
                }
            }
        }

        PopulateAssignedLocationData(vehicleToUpdate);
        return View(vehicleToUpdate);
    }

    // GET: VEHICLES/Delete/5
    public async Task<IActionResult> Delete(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var vehicle = await _context.Vehicles
            .Include(v => v.VehicleLocations)
                .ThenInclude(vl => vl.Location)
            .Include(v => v.RentalVehicles
                .OrderByDescending(rv => rv.Rental.PickupDate))
                .ThenInclude(rv => rv.Rental)
                .ThenInclude(r => r.Customer)
            .AsNoTracking()
            .FirstOrDefaultAsync(m => m.ID == id);

        if (vehicle == null)
        {
            return NotFound();
        }

        return View(vehicle);
    }

    // POST: VEHICLES/Delete/5
    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int? id)
    {
        var vehicle = await _context.Vehicles
            .Include(v => v.VehicleLocations)
                .ThenInclude(vl => vl.Location)
            .Include(v => v.RentalVehicles
                .OrderByDescending(rv => rv.Rental.PickupDate))
                .ThenInclude(rv => rv.Rental)
                .ThenInclude(r => r.Customer)
            .FirstOrDefaultAsync(m => m.ID == id);

        if (vehicle == null)
        {
            return NotFound();
        }

        //Check for Rentals first so we can give a user-friendly message
        if (vehicle.RentalVehicles.Any())
        {
            ModelState.AddModelError("", "Unable to Delete Vehicle. Remember, you cannot delete a " +
                "Vehicle that has been used in a Rental. Remove the Vehicle from its Rentals first.");
            return View(vehicle);
        }

        try
        {
            //Note: Cascade Delete removes the Vehicle's VehicleLocation records
            _context.Vehicles.Remove(vehicle);
            await _context.SaveChangesAsync();
            var returnUrl = ViewData["returnURL"]?.ToString();
            if (string.IsNullOrEmpty(returnUrl))
            {
                return RedirectToAction(nameof(Index));
            }
            return Redirect(returnUrl);
        }
        catch (DbUpdateException dex)
        {
            //Restrict on Vehicle to RentalVehicle means the database will also stop the delete
            //if a Rental was added by another user after the check above
            if (dex.GetBaseException().Message.Contains("FOREIGN KEY constraint failed"))
            {
                ModelState.AddModelError("", "Unable to Delete Vehicle. Remember, you cannot delete a " +
                    "Vehicle that has been used in a Rental.");
            }
            else
            {
                ModelState.AddModelError("", "Unable to delete record. Try again, and if the problem persists see your system administrator.");
            }
        }
        return View(vehicle);
    }

    // Populates the Make, Model and Year dropdowns used to filter the Index.
    // Each list holds the distinct values that are in the Vehicles table.
    private void PopulateFilterDropDownLists()
    {
        ViewData["Make"] = new SelectList(_context.Vehicles.Select(v => v.Make).Distinct().OrderBy(m => m).ToList());

        ViewData["VehicleModel"] = new SelectList(_context.Vehicles.Select(v => v.Model).Distinct().OrderBy(m => m).ToList());

        ViewData["Year"] = new SelectList(_context.Vehicles.Select(v => v.Year).Distinct().OrderByDescending(y => y).ToList());
    }

    /// <summary>
    /// Prepares a collection of checkbox ViewModel objects for each Location.
    /// Sets Assigned = true for Locations where the Vehicle is already available.
    /// </summary>
    /// <param name="vehicle">The Vehicle entity with included VehicleLocations</param>
    private void PopulateAssignedLocationData(Vehicle vehicle)
    {
        //Ensure VehicleLocations are loaded before calling this method
        var allLocations = _context.Locations.OrderBy(l => l.Name).ToList();

        var assignedLocationIds = new HashSet<int>(
            vehicle.VehicleLocations.Select(vl => vl.LocationID));

        var locationOptions = allLocations.Select(location => new CheckOptionVM
        {
            ID = location.ID,
            DisplayText = location.Name,
            Assigned = assignedLocationIds.Contains(location.ID)
        }).ToList();

        ViewData["LocationOptions"] = locationOptions;
    }

    /// <summary>
    /// Updates the VehicleLocations for a Vehicle to match the selected checkboxes.
    /// </summary>
    /// <param name="selectedOptions">IDs of the selected Locations</param>
    /// <param name="vehicleToUpdate">The Vehicle entity to update</param>
    private void UpdateVehicleLocations(string[]? selectedOptions, Vehicle vehicleToUpdate)
    {
        // If no options are selected, clear all Locations
        if (selectedOptions == null || selectedOptions.Length == 0)
        {
            vehicleToUpdate.VehicleLocations = new List<VehicleLocation>();
            return;
        }

        var selectedIds = new HashSet<string>(selectedOptions);
        var currentLocationIds = new HashSet<int>(
            vehicleToUpdate.VehicleLocations.Select(vl => vl.LocationID));

        foreach (var location in _context.Locations)
        {
            string locationIdStr = location.ID.ToString();

            bool isSelected = selectedIds.Contains(locationIdStr);
            bool isCurrentlyAssigned = currentLocationIds.Contains(location.ID);

            if (isSelected && !isCurrentlyAssigned)
            {
                // Add new Location
                vehicleToUpdate.VehicleLocations.Add(new VehicleLocation
                {
                    VehicleID = vehicleToUpdate.ID,
                    LocationID = location.ID
                });
            }
            else if (!isSelected && isCurrentlyAssigned)
            {
                // Remove unselected Location
                var locationToRemove = vehicleToUpdate.VehicleLocations
                    .SingleOrDefault(vl => vl.LocationID == location.ID);

                if (locationToRemove != null)
                {
                    _context.Remove(locationToRemove);
                }
            }
        }
    }

    private bool VehicleExists(int? id)
    {
        return _context.Vehicles.Any(e => e.ID == id);
    }
}
