
using CarRental.CustomControllers;
using CarRental.Data;
using CarRental.Models;
using CarRental.Utilities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

public class CustomerDocumentController : ElephantController
{
    private readonly CarRentalContext _context;

    public CustomerDocumentController(CarRentalContext context)
    {
        _context = context;
    }

    // GET: CUSTOMERDOCUMENT
    [Authorize(Roles = "Admin, Staff, Supervisor")]
    public async Task<IActionResult> Index(int? CustomerID, string? SearchString, string? actionButton, int? page, int? pageSizeID)
    {
        //Count the number of filters applied
        ViewData["Filtering"] = "btn-outline-secondary";
        int numberFilters = 0;

        PopulateDropDownLists();    //Data for Customer Filter DDL

        //Note: we never need the actual file content in the Index
        var documents = _context.CustomerDocuments
            .Include(d => d.Customer)
            .AsNoTracking();

        //Add as many filters as needed
        if (CustomerID.HasValue)
        {
            documents = documents.Where(d => d.CustomerID == CustomerID);
            numberFilters++;
        }
        if (!String.IsNullOrEmpty(SearchString))
        {
            documents = documents.Where(d => d.FileName != null
                && d.FileName.ToUpper().Contains(SearchString.ToUpper()));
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

        //If the Filter button was clicked, start back at page 1
        if (!String.IsNullOrEmpty(actionButton))
        {
            page = 1;
        }

        //Always sort by File Name
        documents = documents.OrderBy(d => d.FileName);

        //Handle Paging
        int pageSize = PageSizeHelper.SetPageSize(HttpContext, pageSizeID, ControllerName());
        ViewData["pageSizeID"] = PageSizeHelper.PageSizeList(pageSize);
        var pagedData = await PaginatedList<CustomerDocument>.CreateAsync(documents.AsNoTracking(), page ?? 1, pageSize);

        return View(pagedData);
    }

    // GET: CUSTOMERDOCUMENT/Edit/5
    [Authorize(Roles = "Admin, Supervisor")]
    public async Task<IActionResult> Edit(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var customerDocument = await _context.CustomerDocuments
            .Include(d => d.Customer)
            .AsNoTracking()
            .FirstOrDefaultAsync(d => d.ID == id);

        if (customerDocument == null)
        {
            return NotFound();
        }

        return View(customerDocument);
    }

    // POST: CUSTOMERDOCUMENT/Edit/5
    // Only the File Name and Description can be changed.
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Admin,Supervisor")]
    public async Task<IActionResult> Edit(int id)
    {
        //Go get the document to update.
        //Note: Include the FileContent so the Change Tracker has the real
        //one and does not try to save the empty FileContent created by the constructor.
        var documentToUpdate = await _context.CustomerDocuments
            .Include(d => d.Customer)
            .Include(d => d.FileContent)
            .FirstOrDefaultAsync(d => d.ID == id);

        //Check that you got it or exit with a not found error
        if (documentToUpdate == null)
        {
            return NotFound();
        }

        //Try updating it with the values posted
        if (await TryUpdateModelAsync<CustomerDocument>(documentToUpdate, "",
            d => d.FileName, d => d.Description))
        {
            if (string.IsNullOrWhiteSpace(documentToUpdate.FileName))
            {
                ModelState.AddModelError("FileName", "You cannot leave the File Name blank.");
            }
            else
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
                    if (!CustomerDocumentExists(documentToUpdate.ID))
                    {
                        return NotFound();
                    }
                    ModelState.AddModelError("", "The record you attempted to edit was modified by another user. " +
                        "Please go back to the list and try again.");
                }
                catch (RetryLimitExceededException /* dex */)
                {
                    ModelState.AddModelError("", "Unable to save changes after multiple attempts. " +
                        "Try again, and if the problem persists, see your system administrator.");
                }
                catch (DbUpdateException)
                {
                    ModelState.AddModelError("", "Unable to save changes. Try again, and if the problem " +
                        "persists see your system administrator.");
                }
            }
        }
        return View(documentToUpdate);
    }

    // GET: CUSTOMERDOCUMENT/Delete/5
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Delete(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var customerDocument = await _context.CustomerDocuments
            .Include(d => d.Customer)
            .AsNoTracking()
            .FirstOrDefaultAsync(d => d.ID == id);

        if (customerDocument == null)
        {
            return NotFound();
        }

        return View(customerDocument);
    }

    // POST: CUSTOMERDOCUMENT/Delete/5
    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var customerDocument = await _context.CustomerDocuments
            .Include(d => d.Customer)
            .Include(d => d.FileContent)
            .FirstOrDefaultAsync(d => d.ID == id);

        try
        {
            if (customerDocument != null)
            {
                //The FileContent is removed by Cascade Delete
                _context.CustomerDocuments.Remove(customerDocument);
            }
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
            ModelState.AddModelError("", "Unable to delete record. Try again, and if the problem " +
                "persists see your system administrator.");
        }
        return View(customerDocument);
    }

    [Authorize(Roles = "Admin,Supervisor")]
    public async Task<FileContentResult> Download(int id)
    {
        var theFile = await _context.UploadedFiles
            .Include(d => d.FileContent)
            .Where(f => f.ID == id)
            .FirstOrDefaultAsync();

        if (theFile?.FileContent?.Content == null || theFile.MimeType == null)
        {
            return new FileContentResult(Array.Empty<byte>(), "application/octet-stream");
        }

        return File(theFile.FileContent.Content, theFile.MimeType, theFile.FileName);
    }

    // Data for the Customer filter in the Index
    private void PopulateDropDownLists(CustomerDocument? customerDocument = null)
    {
        var cQuery = from c in _context.Customers
                     orderby c.LastName, c.FirstName
                     select c;

        ViewData["CustomerID"] = new SelectList(cQuery, "ID", "Summary", customerDocument?.CustomerID);
    }

    private bool CustomerDocumentExists(int id)
    {
        return _context.CustomerDocuments.Any(e => e.ID == id);
    }
}
