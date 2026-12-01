using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace NFLPredictions.Migrations
{
    /// <inheritdoc />
    public partial class AddSavedRecordOwners : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "UserId",
                table: "SavedTeamComparisons",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "UserId",
                table: "PredictionRecords",
                type: "text",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_SavedTeamComparisons_UserId",
                table: "SavedTeamComparisons",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_PredictionRecords_UserId",
                table: "PredictionRecords",
                column: "UserId");

            migrationBuilder.AddForeignKey(
                name: "FK_PredictionRecords_AspNetUsers_UserId",
                table: "PredictionRecords",
                column: "UserId",
                principalTable: "AspNetUsers",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_SavedTeamComparisons_AspNetUsers_UserId",
                table: "SavedTeamComparisons",
                column: "UserId",
                principalTable: "AspNetUsers",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_PredictionRecords_AspNetUsers_UserId",
                table: "PredictionRecords");

            migrationBuilder.DropForeignKey(
                name: "FK_SavedTeamComparisons_AspNetUsers_UserId",
                table: "SavedTeamComparisons");

            migrationBuilder.DropIndex(
                name: "IX_SavedTeamComparisons_UserId",
                table: "SavedTeamComparisons");

            migrationBuilder.DropIndex(
                name: "IX_PredictionRecords_UserId",
                table: "PredictionRecords");

            migrationBuilder.DropColumn(
                name: "UserId",
                table: "SavedTeamComparisons");

            migrationBuilder.DropColumn(
                name: "UserId",
                table: "PredictionRecords");
        }
    }
}
