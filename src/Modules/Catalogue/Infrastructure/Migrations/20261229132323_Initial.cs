using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace Origin.Modules.Catalogue.Infrastructure.Migrations;

/// <inheritdoc />
public partial class _20261229132323_Initial : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.EnsureSchema(
            name: "catalogue");

        migrationBuilder.CreateTable(
            name: "terms",
            schema: "catalogue",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                category = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                field = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                code = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                requires_grind = table.Column<bool>(type: "boolean", nullable: false),
                label = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                retired = table.Column<bool>(type: "boolean", nullable: false),
                version = table.Column<int>(type: "integer", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_terms", x => x.id);
                table.CheckConstraint("ck_terms_grind", "requires_grind = (category = 'coffee' AND field = 'format' AND code = 'ground')");
            });

        migrationBuilder.CreateTable(
            name: "term_history",
            schema: "catalogue",
            columns: table => new
            {
                term_id = table.Column<Guid>(type: "uuid", nullable: false),
                version = table.Column<int>(type: "integer", nullable: false),
                label = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                retired = table.Column<bool>(type: "boolean", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_term_history", x => new { x.term_id, x.version });
                table.ForeignKey(
                    name: "fk_term_history_terms_term_id",
                    column: x => x.term_id,
                    principalSchema: "catalogue",
                    principalTable: "terms",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.InsertData(
            schema: "catalogue",
            table: "terms",
            columns: new[] { "id", "category", "code", "field", "label", "requires_grind", "retired", "version" },
            values: new object[,]
            {
                { new Guid("00000064-0000-0000-0000-000000000000"), "coffee", "chiang_rai", "origin", "เชียงราย", false, false, 1 },
                { new Guid("00000065-0000-0000-0000-000000000000"), "coffee", "nan", "origin", "น่าน", false, false, 1 },
                { new Guid("00000066-0000-0000-0000-000000000000"), "coffee", "washed", "process", "วอช", false, false, 1 },
                { new Guid("00000067-0000-0000-0000-000000000000"), "coffee", "natural", "process", "เนเชอรัล", false, false, 1 },
                { new Guid("00000068-0000-0000-0000-000000000000"), "coffee", "honey", "process", "ฮันนี", false, false, 1 },
                { new Guid("00000069-0000-0000-0000-000000000000"), "coffee", "anaerobic", "process", "แอนแอโรบิก", false, false, 1 },
                { new Guid("0000006a-0000-0000-0000-000000000000"), "coffee", "light", "roast", "อ่อน", false, false, 1 },
                { new Guid("0000006b-0000-0000-0000-000000000000"), "coffee", "medium_light", "roast", "กลางอ่อน", false, false, 1 },
                { new Guid("0000006c-0000-0000-0000-000000000000"), "coffee", "medium", "roast", "กลาง", false, false, 1 },
                { new Guid("0000006d-0000-0000-0000-000000000000"), "coffee", "medium_dark", "roast", "กลางเข้ม", false, false, 1 },
                { new Guid("0000006e-0000-0000-0000-000000000000"), "coffee", "dark", "roast", "เข้ม", false, false, 1 },
                { new Guid("0000006f-0000-0000-0000-000000000000"), "coffee", "whole_bean", "format", "เมล็ด", false, false, 1 },
                { new Guid("00000070-0000-0000-0000-000000000000"), "coffee", "ground", "format", "บด", true, false, 1 },
                { new Guid("00000071-0000-0000-0000-000000000000"), "coffee", "fine", "grind", "ละเอียด", false, false, 1 },
                { new Guid("00000072-0000-0000-0000-000000000000"), "coffee", "medium", "grind", "ปานกลาง", false, false, 1 },
                { new Guid("00000073-0000-0000-0000-000000000000"), "coffee", "coarse", "grind", "หยาบ", false, false, 1 },
                { new Guid("00000074-0000-0000-0000-000000000000"), "coffee", "fruity", "tag", "ผลไม้", false, false, 1 },
                { new Guid("00000075-0000-0000-0000-000000000000"), "coffee", "floral", "tag", "ดอกไม้", false, false, 1 },
                { new Guid("00000076-0000-0000-0000-000000000000"), "coffee", "nutty", "tag", "ถั่ว", false, false, 1 },
                { new Guid("00000077-0000-0000-0000-000000000000"), "coffee", "chocolate", "tag", "ช็อกโกแลต", false, false, 1 },
                { new Guid("00000078-0000-0000-0000-000000000000"), "coffee", "caramel", "tag", "คาราเมล", false, false, 1 },
                { new Guid("00000079-0000-0000-0000-000000000000"), "coffee", "spicy", "tag", "เครื่องเทศ", false, false, 1 },
                { new Guid("0000007a-0000-0000-0000-000000000000"), "coffee", "fresh", "taste", "สดชื่น", false, false, 1 },
                { new Guid("0000007b-0000-0000-0000-000000000000"), "coffee", "sweet", "taste", "หอมหวาน", false, false, 1 },
                { new Guid("0000007c-0000-0000-0000-000000000000"), "coffee", "smooth", "taste", "นุ่มนวล", false, false, 1 },
                { new Guid("0000007d-0000-0000-0000-000000000000"), "coffee", "intense", "taste", "เข้มข้น", false, false, 1 },
                { new Guid("000000c8-0000-0000-0000-000000000000"), "tea", "chiang_rai", "origin", "เชียงราย", false, false, 1 },
                { new Guid("000000c9-0000-0000-0000-000000000000"), "tea", "nan", "origin", "น่าน", false, false, 1 },
                { new Guid("000000ca-0000-0000-0000-000000000000"), "tea", "green", "type", "ชาเขียว", false, false, 1 },
                { new Guid("000000cb-0000-0000-0000-000000000000"), "tea", "black", "type", "ชาดำ", false, false, 1 },
                { new Guid("000000cc-0000-0000-0000-000000000000"), "tea", "white", "type", "ชาขาว", false, false, 1 },
                { new Guid("000000cd-0000-0000-0000-000000000000"), "tea", "oolong", "type", "ชาอู่หลง", false, false, 1 },
                { new Guid("000000ce-0000-0000-0000-000000000000"), "tea", "yellow", "type", "ชาเหลือง", false, false, 1 },
                { new Guid("000000cf-0000-0000-0000-000000000000"), "tea", "dark", "type", "ชาหมัก", false, false, 1 },
                { new Guid("000000d0-0000-0000-0000-000000000000"), "tea", "steamed", "processing", "นึ่ง", false, false, 1 },
                { new Guid("000000d1-0000-0000-0000-000000000000"), "tea", "pan_fired", "processing", "คั่วกระทะ", false, false, 1 },
                { new Guid("000000d2-0000-0000-0000-000000000000"), "tea", "roasted", "processing", "อบคั่ว", false, false, 1 },
                { new Guid("000000d3-0000-0000-0000-000000000000"), "tea", "oxidized", "processing", "ออกซิไดซ์", false, false, 1 },
                { new Guid("000000d4-0000-0000-0000-000000000000"), "tea", "fermented", "processing", "หมัก", false, false, 1 },
                { new Guid("000000d5-0000-0000-0000-000000000000"), "tea", "loose_leaf", "format", "ใบชา", false, false, 1 },
                { new Guid("000000d6-0000-0000-0000-000000000000"), "tea", "tea_bag", "format", "ถุงชา", false, false, 1 },
                { new Guid("000000d7-0000-0000-0000-000000000000"), "tea", "floral", "tag", "ดอกไม้", false, false, 1 },
                { new Guid("000000d8-0000-0000-0000-000000000000"), "tea", "fruity", "tag", "ผลไม้", false, false, 1 },
                { new Guid("000000d9-0000-0000-0000-000000000000"), "tea", "vegetal", "tag", "พืชผัก", false, false, 1 },
                { new Guid("000000da-0000-0000-0000-000000000000"), "tea", "honey", "tag", "น้ำผึ้ง", false, false, 1 },
                { new Guid("000000db-0000-0000-0000-000000000000"), "tea", "toasted", "tag", "กลิ่นคั่ว", false, false, 1 },
                { new Guid("000000dc-0000-0000-0000-000000000000"), "tea", "earthy", "tag", "กลิ่นดิน", false, false, 1 },
                { new Guid("000000dd-0000-0000-0000-000000000000"), "tea", "fresh", "taste", "สดชื่น", false, false, 1 },
                { new Guid("000000de-0000-0000-0000-000000000000"), "tea", "sweet", "taste", "หอมหวาน", false, false, 1 },
                { new Guid("000000df-0000-0000-0000-000000000000"), "tea", "smooth", "taste", "นุ่มนวล", false, false, 1 },
                { new Guid("000000e0-0000-0000-0000-000000000000"), "tea", "intense", "taste", "เข้มข้น", false, false, 1 },
                { new Guid("0000012c-0000-0000-0000-000000000000"), "matcha", "uji", "origin", "อูจิ", false, false, 1 },
                { new Guid("0000012d-0000-0000-0000-000000000000"), "matcha", "nishio", "origin", "นิชิโอะ", false, false, 1 },
                { new Guid("0000012e-0000-0000-0000-000000000000"), "matcha", "whisking", "intended_use", "ชงแบบตี", false, false, 1 },
                { new Guid("0000012f-0000-0000-0000-000000000000"), "matcha", "latte", "intended_use", "ลาเต้", false, false, 1 },
                { new Guid("00000130-0000-0000-0000-000000000000"), "matcha", "culinary", "intended_use", "ทำอาหารและขนม", false, false, 1 },
                { new Guid("00000131-0000-0000-0000-000000000000"), "matcha", "powder", "format", "ผง", false, false, 1 },
                { new Guid("00000132-0000-0000-0000-000000000000"), "matcha", "umami", "tag", "อูมามิ", false, false, 1 },
                { new Guid("00000133-0000-0000-0000-000000000000"), "matcha", "grassy", "tag", "กลิ่นหญ้า", false, false, 1 },
                { new Guid("00000134-0000-0000-0000-000000000000"), "matcha", "creamy", "tag", "ครีม", false, false, 1 },
                { new Guid("00000135-0000-0000-0000-000000000000"), "matcha", "nutty", "tag", "ถั่ว", false, false, 1 },
                { new Guid("00000136-0000-0000-0000-000000000000"), "matcha", "sweet", "tag", "หวาน", false, false, 1 },
                { new Guid("00000137-0000-0000-0000-000000000000"), "matcha", "bitter", "tag", "ขม", false, false, 1 },
                { new Guid("00000138-0000-0000-0000-000000000000"), "matcha", "fresh", "taste", "สดชื่น", false, false, 1 },
                { new Guid("00000139-0000-0000-0000-000000000000"), "matcha", "sweet", "taste", "หอมหวาน", false, false, 1 },
                { new Guid("0000013a-0000-0000-0000-000000000000"), "matcha", "smooth", "taste", "นุ่มนวล", false, false, 1 },
                { new Guid("0000013b-0000-0000-0000-000000000000"), "matcha", "intense", "taste", "เข้มข้น", false, false, 1 },
                { new Guid("00000190-0000-0000-0000-000000000000"), "craft_chocolate", "chanthaburi", "cacao_origin", "จันทบุรี", false, false, 1 },
                { new Guid("00000191-0000-0000-0000-000000000000"), "craft_chocolate", "chumphon", "cacao_origin", "ชุมพร", false, false, 1 },
                { new Guid("00000192-0000-0000-0000-000000000000"), "craft_chocolate", "dark", "type", "ดาร์กช็อกโกแลต", false, false, 1 },
                { new Guid("00000193-0000-0000-0000-000000000000"), "craft_chocolate", "milk", "type", "ช็อกโกแลตนม", false, false, 1 },
                { new Guid("00000194-0000-0000-0000-000000000000"), "craft_chocolate", "white", "type", "ไวต์ช็อกโกแลต", false, false, 1 },
                { new Guid("00000195-0000-0000-0000-000000000000"), "craft_chocolate", "bar", "format", "แท่ง", false, false, 1 },
                { new Guid("00000196-0000-0000-0000-000000000000"), "craft_chocolate", "pieces", "format", "ชิ้น", false, false, 1 },
                { new Guid("00000197-0000-0000-0000-000000000000"), "craft_chocolate", "powder", "format", "ผง", false, false, 1 },
                { new Guid("00000198-0000-0000-0000-000000000000"), "craft_chocolate", "fruity", "tag", "ผลไม้", false, false, 1 },
                { new Guid("00000199-0000-0000-0000-000000000000"), "craft_chocolate", "nutty", "tag", "ถั่ว", false, false, 1 },
                { new Guid("0000019a-0000-0000-0000-000000000000"), "craft_chocolate", "caramel", "tag", "คาราเมล", false, false, 1 },
                { new Guid("0000019b-0000-0000-0000-000000000000"), "craft_chocolate", "floral", "tag", "ดอกไม้", false, false, 1 },
                { new Guid("0000019c-0000-0000-0000-000000000000"), "craft_chocolate", "earthy", "tag", "กลิ่นดิน", false, false, 1 },
                { new Guid("0000019d-0000-0000-0000-000000000000"), "craft_chocolate", "spicy", "tag", "เครื่องเทศ", false, false, 1 },
                { new Guid("0000019e-0000-0000-0000-000000000000"), "craft_chocolate", "fresh", "taste", "สดชื่น", false, false, 1 },
                { new Guid("0000019f-0000-0000-0000-000000000000"), "craft_chocolate", "sweet", "taste", "หอมหวาน", false, false, 1 },
                { new Guid("000001a0-0000-0000-0000-000000000000"), "craft_chocolate", "smooth", "taste", "นุ่มนวล", false, false, 1 },
                { new Guid("000001a1-0000-0000-0000-000000000000"), "craft_chocolate", "intense", "taste", "เข้มข้น", false, false, 1 }
            });

        migrationBuilder.Sql("""
            INSERT INTO catalogue.term_history (term_id, version, label, retired)
            SELECT id, version, label, retired FROM catalogue.terms;
            """);

        migrationBuilder.CreateIndex(
            name: "ix_terms_category_field_code",
            schema: "catalogue",
            table: "terms",
            columns: new[] { "category", "field", "code" },
            unique: true);

        migrationBuilder.Sql("""
            REVOKE UPDATE, DELETE, TRUNCATE ON catalogue.terms FROM business_app;
            GRANT UPDATE (label, retired, version) ON catalogue.terms TO business_app;
            REVOKE UPDATE, DELETE, TRUNCATE ON catalogue.term_history FROM business_app;
            """);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "term_history",
            schema: "catalogue");

        migrationBuilder.DropTable(
            name: "terms",
            schema: "catalogue");
    }
}
