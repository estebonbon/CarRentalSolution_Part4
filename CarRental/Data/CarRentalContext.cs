using CarRental.Models;
using Microsoft.EntityFrameworkCore;

namespace CarRental.Data
{
    public class CarRentalContext : DbContext
    {
        //To give access to IHttpContextAccessor for Audit Data with IAuditable
        private readonly IHttpContextAccessor _httpContextAccessor;

        //Property to hold the UserName value
        public string UserName
        {
            get; private set;
        }

        public CarRentalContext(DbContextOptions<CarRentalContext> options, IHttpContextAccessor httpContextAccessor)
            : base(options)
        {
            _httpContextAccessor = httpContextAccessor;
            if (_httpContextAccessor.HttpContext != null)
            {
                //We have a HttpContext, but there might not be anyone Authenticated
                UserName = _httpContextAccessor.HttpContext?.User.Identity?.Name ?? "Unknown";
            }
            else
            {
                //No HttpContext so seeding data
                UserName = "Seed Data";
            }
        }

        //Used by the CarRentalInitializer when seeding data
        public CarRentalContext(DbContextOptions<CarRentalContext> options)
            : base(options)
        {
            _httpContextAccessor = null!;
            UserName = "Seed Data";
        }

        public DbSet<Employee> Employees { get; set; }

        public DbSet<Reservation> Reservations { get; set; }

        public DbSet<MembershipType> MembershipTypes { get; set; }

        public DbSet<Customer> Customers { get; set; }

        public DbSet<Location> Locations { get; set; }

        public DbSet<Vehicle> Vehicles { get; set; }

        public DbSet<VehicleLocation> VehicleLocations { get; set; }

        public DbSet<Rental> Rentals { get; set; }

        public DbSet<CustomerReservation> CustomerReservations { get; set; }

        public DbSet<RentalVehicle> RentalVehicles { get; set; }

        public DbSet<UploadedFile> UploadedFiles { get; set; }

        public DbSet<CustomerDocument> CustomerDocuments { get; set; }

        public DbSet<CustomerPhoto> CustomerPhotos { get; set; }

        public DbSet<CustomerThumbnail> CustomerThumbnails { get; set; }

        public DbSet<VehicleCategory> VehicleCategories { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            // Add a unique index to the Reservation Number
            modelBuilder.Entity<Reservation>()
                .HasIndex(r => r.ReservationNumber)
                .IsUnique();

            // Add a unique index to the Employee Email
            modelBuilder.Entity<Employee>()
                .HasIndex(e => e.Email)
                .IsUnique();

            // Add a unique index to the Driver License
            modelBuilder.Entity<Customer>()
                .HasIndex(c => c.DriverLicense)
                .IsUnique();

            // Prevent Cascade Delete from Employee to Reservation
            modelBuilder.Entity<Employee>()
                .HasMany(e => e.Reservations)
                .WithOne(r => r.Employee)
                .HasForeignKey(r => r.EmployeeID)
                .OnDelete(DeleteBehavior.Restrict);

            // Prevent Cascade Delete from MembershipType to Customer
            modelBuilder.Entity<MembershipType>()
                .HasMany(m => m.Customers)
                .WithOne(c => c.MembershipType)
                .HasForeignKey(c => c.MembershipTypeID)
                .OnDelete(DeleteBehavior.Restrict);

            //Many to Many Intersection
            //Composite Primary Key for VehicleLocation
            modelBuilder.Entity<VehicleLocation>()
                .HasKey(vl => new { vl.VehicleID, vl.LocationID });

            // Add a unique index to the Location Name
            modelBuilder.Entity<Location>()
                .HasIndex(l => l.Name)
                .IsUnique();

            // Add a unique index to the Vehicle License Plate
            modelBuilder.Entity<Vehicle>()
                .HasIndex(v => v.LicensePlate)
                .IsUnique();

            // Add a unique index to the Rental Number
            modelBuilder.Entity<Rental>()
                .HasIndex(r => r.RentalNumber)
                .IsUnique();

            // Prevent Cascade Delete from Location to Reservation
            // so we cannot delete a Location that has Reservations
            modelBuilder.Entity<Location>()
                .HasMany(l => l.Reservations)
                .WithOne(r => r.Location)
                .HasForeignKey(r => r.LocationID)
                .OnDelete(DeleteBehavior.Restrict);

            // Prevent Cascade Delete from Location to VehicleLocation
            // so we cannot delete a Location that still has Vehicles assigned
            modelBuilder.Entity<VehicleLocation>()
                .HasOne(vl => vl.Location)
                .WithMany(l => l.VehicleLocations)
                .HasForeignKey(vl => vl.LocationID)
                .OnDelete(DeleteBehavior.Restrict);

            // Allow Cascade Delete from Vehicle to VehicleLocation
            // When a Vehicle is deleted, its VehicleLocation records are deleted too
            modelBuilder.Entity<VehicleLocation>()
                .HasOne(vl => vl.Vehicle)
                .WithMany(v => v.VehicleLocations)
                .HasForeignKey(vl => vl.VehicleID)
                .OnDelete(DeleteBehavior.Cascade);

            // Prevent Cascade Delete from Customer to Rental
            modelBuilder.Entity<Customer>()
                .HasMany(c => c.Rentals)
                .WithOne(r => r.Customer)
                .HasForeignKey(r => r.CustomerID)
                .OnDelete(DeleteBehavior.Restrict);

            // Prevent Cascade Delete from Employee to Rental
            // Note: EmployeeID is nullable, so we set Restrict explicitly.
            // Otherwise deleting an Employee would just clear EmployeeID on their Rentals.
            modelBuilder.Entity<Employee>()
                .HasMany(e => e.Rentals)
                .WithOne(r => r.Employee)
                .HasForeignKey(r => r.EmployeeID)
                .OnDelete(DeleteBehavior.Restrict);

            //Many to Many Intersection
            //Composite Primary Key for CustomerReservation
            modelBuilder.Entity<CustomerReservation>()
                .HasKey(cr => new { cr.CustomerID, cr.ReservationID });

            // Prevent Cascade Delete from Customer to CustomerReservation
            // so we cannot delete a Customer that has Reservations
            modelBuilder.Entity<CustomerReservation>()
                .HasOne(cr => cr.Customer)
                .WithMany(c => c.CustomerReservations)
                .HasForeignKey(cr => cr.CustomerID)
                .OnDelete(DeleteBehavior.Restrict);

            // Allow Cascade Delete from Reservation to CustomerReservation
            // When a Reservation is deleted, its CustomerReservation records are deleted too
            modelBuilder.Entity<CustomerReservation>()
                .HasOne(cr => cr.Reservation)
                .WithMany(r => r.CustomerReservations)
                .HasForeignKey(cr => cr.ReservationID)
                .OnDelete(DeleteBehavior.Cascade);

            //Many to Many Intersection
            //Composite Primary Key for RentalVehicle
            modelBuilder.Entity<RentalVehicle>()
                .HasKey(rv => new { rv.RentalID, rv.VehicleID });

            // Allow Cascade Delete from Rental to RentalVehicle
            // When a Rental is deleted, its RentalVehicle records are deleted too
            modelBuilder.Entity<RentalVehicle>()
                .HasOne(rv => rv.Rental)
                .WithMany(r => r.RentalVehicles)
                .HasForeignKey(rv => rv.RentalID)
                .OnDelete(DeleteBehavior.Cascade);

            // Prevent Cascade Delete from Vehicle to RentalVehicle
            // so we cannot delete a Vehicle that has been used in a Rental
            modelBuilder.Entity<RentalVehicle>()
                .HasOne(rv => rv.Vehicle)
                .WithMany(v => v.RentalVehicles)
                .HasForeignKey(rv => rv.VehicleID)
                .OnDelete(DeleteBehavior.Restrict);

            // Allow Cascade Delete from Customer to CustomerDocument
            // When a Customer is deleted, all of their uploaded documents are deleted too.
            // (Their FileContent is removed by the cascade from UploadedFile to FileContent.)
            modelBuilder.Entity<CustomerDocument>()
                .HasOne(d => d.Customer)
                .WithMany(c => c.CustomerDocuments)
                .HasForeignKey(d => d.CustomerID)
                .OnDelete(DeleteBehavior.Cascade);

            // CustomerPhoto and CustomerThumbnail use the default Cascade Delete

            //Add a unique index to the AppointmentReason ReasonName
            modelBuilder.Entity<VehicleCategory>()
            .HasIndex(vc => vc.Name) //Avoids duplicates
            .IsUnique();

        }

        //Basic Auditing: Customer, Vehicle and Reservation inherit from Auditable (IAuditable),
        //so the four audit fields are set automatically every time changes are saved.
        public override int SaveChanges(bool acceptAllChangesOnSuccess)
        {
            OnBeforeSaving();
            return base.SaveChanges(acceptAllChangesOnSuccess);
        }

        public override Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess, CancellationToken cancellationToken = default(CancellationToken))
        {
            OnBeforeSaving();
            return base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
        }

        private void OnBeforeSaving()
        {
            var entries = ChangeTracker.Entries();
            foreach (var entry in entries)
            {
                if (entry.Entity is IAuditable trackable)
                {
                    var now = DateTime.UtcNow;
                    switch (entry.State)
                    {
                        case EntityState.Modified:
                            trackable.UpdatedOn = now;
                            trackable.UpdatedBy = UserName;
                            break;

                        case EntityState.Added:
                            trackable.CreatedOn = now;
                            trackable.CreatedBy = UserName;
                            trackable.UpdatedOn = now;
                            trackable.UpdatedBy = UserName;
                            break;
                    }
                }
            }
        }
    }
}
