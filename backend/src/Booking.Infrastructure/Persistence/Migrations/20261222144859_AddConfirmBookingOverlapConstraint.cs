using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Booking.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddConfirmBookingOverlapConstraint : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("CREATE EXTENSION IF NOT EXISTS btree_gist;");

            migrationBuilder.Sql("""
                ALTER TABLE bookings
                ADD CONSTRAINT no_overlapping_confirmed_bookings
                EXCLUDE USING gist (
                    resource_id WITH =,
                    tstzrange(start_at, end_at, '[)') WITH &&
                )
                WHERE (status = 'Confirmed');
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                ALTER TABLE bookings
                DROP CONSTRAINT IF EXISTS no_overlapping_confirmed_bookings;
                """);
        }
    }
}
