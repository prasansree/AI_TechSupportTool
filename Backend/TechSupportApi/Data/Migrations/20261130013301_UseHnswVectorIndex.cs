using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TechSupportApi.Data.Migrations
{
    /// <inheritdoc />
    public partial class UseHnswVectorIndex : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "idx_document_embedding",
                schema: "wcs",
                table: "document_chunks");

            migrationBuilder.CreateIndex(
                name: "idx_document_embedding",
                schema: "wcs",
                table: "document_chunks",
                column: "embedding")
                .Annotation("Npgsql:IndexMethod", "hnsw")
                .Annotation("Npgsql:IndexOperators", new[] { "vector_cosine_ops" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "idx_document_embedding",
                schema: "wcs",
                table: "document_chunks");

            migrationBuilder.CreateIndex(
                name: "idx_document_embedding",
                schema: "wcs",
                table: "document_chunks",
                column: "embedding")
                .Annotation("Npgsql:IndexMethod", "ivfflat")
                .Annotation("Npgsql:IndexOperators", new[] { "vector_cosine_ops" })
                .Annotation("Npgsql:StorageParameter:lists", 100);
        }
    }
}
