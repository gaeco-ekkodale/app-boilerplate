using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Gaeco.Boilerplate.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class OwnReading : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "own_batch",
                columns: table => new
                {
                    use_case_id = table.Column<Guid>(type: "uuid", nullable: false),
                    batch_id = table.Column<string>(type: "text", nullable: false, collation: "C"),
                    nodes = table.Column<int>(type: "integer", nullable: false),
                    relations = table.Column<int>(type: "integer", nullable: false),
                    conflicts = table.Column<int>(type: "integer", nullable: false),
                    generation = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_own_batch", x => new { x.use_case_id, x.batch_id });
                });

            migrationBuilder.CreateTable(
                name: "own_checkpoint",
                columns: table => new
                {
                    topic = table.Column<string>(type: "text", nullable: false, collation: "C"),
                    topic_id = table.Column<string>(type: "text", nullable: true),
                    next_offset = table.Column<long>(type: "bigint", nullable: false),
                    generation = table.Column<long>(type: "bigint", nullable: false),
                    rebuilding = table.Column<bool>(type: "boolean", nullable: false),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_own_checkpoint", x => x.topic);
                });

            migrationBuilder.CreateTable(
                name: "own_node",
                columns: table => new
                {
                    use_case_id = table.Column<Guid>(type: "uuid", nullable: false),
                    node_id = table.Column<string>(type: "text", nullable: false, collation: "C"),
                    classification = table.Column<string>(type: "text", nullable: false, collation: "C"),
                    status = table.Column<string>(type: "text", nullable: false),
                    version = table.Column<long>(type: "bigint", nullable: false),
                    property_values = table.Column<string>(type: "jsonb", nullable: false),
                    caused_by = table.Column<string>(type: "text", nullable: false),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    generation = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_own_node", x => new { x.use_case_id, x.node_id });
                });

            migrationBuilder.CreateTable(
                name: "own_relation",
                columns: table => new
                {
                    use_case_id = table.Column<Guid>(type: "uuid", nullable: false),
                    subject = table.Column<string>(type: "text", nullable: false, collation: "C"),
                    predicate = table.Column<string>(type: "text", nullable: false, collation: "C"),
                    @object = table.Column<string>(name: "object", type: "text", nullable: false, collation: "C"),
                    generation = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_own_relation", x => new { x.use_case_id, x.subject, x.predicate, x.@object });
                });

            migrationBuilder.CreateTable(
                name: "own_use_case",
                columns: table => new
                {
                    use_case_id = table.Column<Guid>(type: "uuid", nullable: false),
                    name = table.Column<string>(type: "text", nullable: false),
                    generation = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_own_use_case", x => x.use_case_id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_own_node_use_case_id_classification",
                table: "own_node",
                columns: new[] { "use_case_id", "classification" });

            migrationBuilder.CreateIndex(
                name: "IX_own_relation_use_case_id_object",
                table: "own_relation",
                columns: new[] { "use_case_id", "object" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "own_batch");

            migrationBuilder.DropTable(
                name: "own_checkpoint");

            migrationBuilder.DropTable(
                name: "own_node");

            migrationBuilder.DropTable(
                name: "own_relation");

            migrationBuilder.DropTable(
                name: "own_use_case");
        }
    }
}
