using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace NFLPredictions.Migrations
{
    /// <inheritdoc />
    public partial class MakePredictionProbabilitiesOptional : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<double>(
                name: "HomeWinProbability",
                table: "PredictionRecords",
                type: "double precision",
                nullable: true,
                oldClrType: typeof(double),
                oldType: "double precision");

            migrationBuilder.AlterColumn<double>(
                name: "AwayWinProbability",
                table: "PredictionRecords",
                type: "double precision",
                nullable: true,
                oldClrType: typeof(double),
                oldType: "double precision");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<double>(
                name: "HomeWinProbability",
                table: "PredictionRecords",
                type: "double precision",
                nullable: false,
                defaultValue: 50.0,
                oldClrType: typeof(double),
                oldType: "double precision",
                oldNullable: true);

            migrationBuilder.AlterColumn<double>(
                name: "AwayWinProbability",
                table: "PredictionRecords",
                type: "double precision",
                nullable: false,
                defaultValue: 50.0,
                oldClrType: typeof(double),
                oldType: "double precision",
                oldNullable: true);
        }
    }
}
