using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace OnlineCodingCompetition.Data.Migrations
{
    /// <inheritdoc />
    public partial class LanguageCodeAndSourceFile : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "FileExtension",
                table: "ProgrammingLanguages");

            migrationBuilder.AddColumn<string>(
                name: "Code",
                table: "ProgrammingLanguages",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "SourceFileName",
                table: "ProgrammingLanguages",
                type: "nvarchar(50)",
                maxLength: 50,
                nullable: false,
                defaultValue: "");

            migrationBuilder.UpdateData(
                table: "ProgrammingLanguages",
                keyColumn: "Id",
                keyValue: 1,
                columns: new[] { "Code", "SourceFileName" },
                values: new object[] { "cpp", "main.cpp" });

            migrationBuilder.UpdateData(
                table: "ProgrammingLanguages",
                keyColumn: "Id",
                keyValue: 2,
                columns: new[] { "Code", "CompileCommand", "RunCommand", "SourceFileName" },
                values: new object[] { "csharp", null, "dotnet main.dll", "main.cs" });

            migrationBuilder.UpdateData(
                table: "ProgrammingLanguages",
                keyColumn: "Id",
                keyValue: 3,
                columns: new[] { "Code", "Name", "RunCommand", "SourceFileName" },
                values: new object[] { "java", "Java", "java -Xss64m Main", "Main.java" });

            migrationBuilder.UpdateData(
                table: "ProgrammingLanguages",
                keyColumn: "Id",
                keyValue: 4,
                columns: new[] { "Code", "SourceFileName" },
                values: new object[] { "python", "main.py" });

            migrationBuilder.UpdateData(
                table: "ProgrammingLanguages",
                keyColumn: "Id",
                keyValue: 5,
                columns: new[] { "Code", "SourceFileName" },
                values: new object[] { "javascript", "main.js" });

            migrationBuilder.CreateIndex(
                name: "IX_ProgrammingLanguages_Code",
                table: "ProgrammingLanguages",
                column: "Code",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_ProgrammingLanguages_Code",
                table: "ProgrammingLanguages");

            migrationBuilder.DropColumn(
                name: "Code",
                table: "ProgrammingLanguages");

            migrationBuilder.DropColumn(
                name: "SourceFileName",
                table: "ProgrammingLanguages");

            migrationBuilder.AddColumn<string>(
                name: "FileExtension",
                table: "ProgrammingLanguages",
                type: "nvarchar(10)",
                maxLength: 10,
                nullable: false,
                defaultValue: "");

            migrationBuilder.UpdateData(
                table: "ProgrammingLanguages",
                keyColumn: "Id",
                keyValue: 1,
                column: "FileExtension",
                value: ".cpp");

            migrationBuilder.UpdateData(
                table: "ProgrammingLanguages",
                keyColumn: "Id",
                keyValue: 2,
                columns: new[] { "CompileCommand", "FileExtension", "RunCommand" },
                values: new object[] { "dotnet build -c Release -o out", ".cs", "dotnet out/Solution.dll" });

            migrationBuilder.UpdateData(
                table: "ProgrammingLanguages",
                keyColumn: "Id",
                keyValue: 3,
                columns: new[] { "FileExtension", "Name", "RunCommand" },
                values: new object[] { ".java", "Java 21", "java Main" });

            migrationBuilder.UpdateData(
                table: "ProgrammingLanguages",
                keyColumn: "Id",
                keyValue: 4,
                column: "FileExtension",
                value: ".py");

            migrationBuilder.UpdateData(
                table: "ProgrammingLanguages",
                keyColumn: "Id",
                keyValue: 5,
                column: "FileExtension",
                value: ".js");
        }
    }
}
