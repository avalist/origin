using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Origin.Modules.Catalogue.Infrastructure.Migrations;

/// <inheritdoc />
public partial class _20270101052654_ProductDiscovery : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        // Names its collation, so that letters and punctuation are the same on every server. The stored columns keep
        // what it returned, so changing it later means creating them again.
        migrationBuilder.Sql("""
            CREATE FUNCTION catalogue.search_form(value text) RETURNS text
            LANGUAGE sql IMMUTABLE STRICT PARALLEL SAFE
            RETURN regexp_replace(
                btrim(regexp_replace(
                    regexp_replace(lower(normalize(value, NFKC) COLLATE "pg_c_utf8"), '[\u0E47-\u0E4C\u0E4E]', '', 'g'),
                    '[[:space:][:punct:]]+', ' ', 'g')),
                '([^0-9\u0E50-\u0E59])\1+', '\1', 'g');
            """);

        migrationBuilder.AddColumn<DateTimeOffset>(
            name: "first_published_at",
            schema: "catalogue",
            table: "products",
            type: "timestamp with time zone",
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "search_notes",
            schema: "catalogue",
            table: "listing_revisions",
            type: "text",
            nullable: true,
            computedColumnSql: "catalogue.search_form(notes)",
            stored: true);

        migrationBuilder.AddColumn<string>(
            name: "search_title",
            schema: "catalogue",
            table: "listing_revisions",
            type: "text",
            nullable: true,
            computedColumnSql: "catalogue.search_form(title)",
            stored: true);

        migrationBuilder.CreateTable(
            name: "search_words",
            schema: "catalogue",
            columns: table => new
            {
                category = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                field = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                code = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                word = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_search_words", x => new { x.category, x.field, x.code, x.word });
            });

        // Every product keeps the moment when a version was first published. A version that an operator put into review
        // was published before that, without a review unless it had passed one already. Run this again for products that
        // earlier code published after the migration.
        migrationBuilder.Sql("""
            UPDATE catalogue.products p SET first_published_at = first.at
            FROM (
                SELECT brand_id, product_id, min(CASE
                    WHEN review_cause = 'operator' AND (passed_at IS NULL OR passed_at >= review_at) THEN submitted_at
                    WHEN passed_at IS NOT NULL THEN passed_at
                    WHEN NOT needs_review THEN submitted_at END) AS at
                FROM catalogue.listing_revisions
                GROUP BY brand_id, product_id
            ) first
            WHERE p.brand_id = first.brand_id AND p.id = first.product_id AND p.first_published_at IS NULL;
            """);

        // A row for each category that has the term.
        migrationBuilder.Sql("""
            INSERT INTO catalogue.search_words (category, field, code, word) VALUES
                ('coffee', 'category', 'coffee', 'กาแฟ'), ('coffee', 'category', 'coffee', 'coffee'),
                ('tea', 'category', 'tea', 'ชา'), ('tea', 'category', 'tea', 'tea'),
                ('matcha', 'category', 'matcha', 'มัทฉะ'), ('matcha', 'category', 'matcha', 'มัจฉะ'),
                ('matcha', 'category', 'matcha', 'มัชฉะ'), ('matcha', 'category', 'matcha', 'matcha'),
                ('craft_chocolate', 'category', 'craft_chocolate', 'คราฟต์ช็อกโกแลต'),
                ('craft_chocolate', 'category', 'craft_chocolate', 'คราฟท์ช็อกโกแลต'),
                ('craft_chocolate', 'category', 'craft_chocolate', 'ช็อกโกแลต'),
                ('craft_chocolate', 'category', 'craft_chocolate', 'ช็อคโกแลต'),
                ('craft_chocolate', 'category', 'craft_chocolate', 'โกโก้'),
                ('craft_chocolate', 'category', 'craft_chocolate', 'คาเคา'),
                ('craft_chocolate', 'category', 'craft_chocolate', 'chocolate'),
                ('craft_chocolate', 'category', 'craft_chocolate', 'cacao'),
                ('craft_chocolate', 'category', 'craft_chocolate', 'cocoa');

            INSERT INTO catalogue.search_words (category, field, code, word)
            SELECT term.category, term.field, term.code, listed.word
            FROM (VALUES
                (NULL, 'taste', 'fresh', ARRAY['เปรี้ยว', 'bright']),
                (NULL, 'taste', 'sweet', ARRAY['หวาน']),
                (NULL, 'taste', 'smooth', ARRAY['นุ่ม', 'กลมกล่อม', 'balanced', 'mild']),
                (NULL, 'taste', 'intense', ARRAY['เข้ม', 'bold', 'strong']),
                ('coffee', 'process', 'washed', ARRAY['ล้าง', 'เปียก', 'wash']),
                ('coffee', 'process', 'natural', ARRAY['แห้ง', 'ตากแห้ง', 'เนเชอรอล']),
                ('coffee', 'process', 'anaerobic', ARRAY['แอนาโรบิก', 'ไม่ใช้อากาศ']),
                ('coffee', 'roast', 'light', ARRAY['คั่วอ่อน']),
                ('coffee', 'roast', 'medium_light', ARRAY['คั่วกลางอ่อน']),
                ('coffee', 'roast', 'medium', ARRAY['คั่วกลาง']),
                ('coffee', 'roast', 'medium_dark', ARRAY['คั่วกลางเข้ม']),
                ('coffee', 'roast', 'dark', ARRAY['คั่วเข้ม']),
                (NULL, 'format', 'whole_bean', ARRAY['เมล็ดกาแฟ', 'beans']),
                (NULL, 'format', 'ground', ARRAY['กาแฟบด', 'ผงกาแฟ']),
                (NULL, 'format', 'loose_leaf', ARRAY['ชาใบ']),
                (NULL, 'format', 'tea_bag', ARRAY['ชาซอง']),
                (NULL, 'type', 'oolong', ARRAY['อูหลง']),
                ('tea', 'type', 'dark', ARRAY['ผูเออร์', 'puerh']),
                ('craft_chocolate', 'type', 'dark', ARRAY['ดาร์ก']),
                (NULL, 'type', 'milk', ARRAY['นม']),
                (NULL, 'origin', 'chiang_rai', ARRAY['chiangrai']),
                (NULL, 'origin', 'uji', ARRAY['อุจิ']),
                (NULL, 'origin', 'nishio', ARRAY['นิชิโอ']),
                (NULL, 'intended_use', 'culinary', ARRAY['ทำขนม', 'เบเกอรี', 'baking']),
                (NULL, 'tag', 'fruity', ARRAY['ฟรุตตี้', 'fruit']),
                (NULL, 'tag', 'floral', ARRAY['flower']),
                (NULL, 'tag', 'nutty', ARRAY['นัตตี้', 'nut']),
                (NULL, 'tag', 'chocolate', ARRAY['ช็อคโกแลต'])
            ) AS known (category, field, code, words)
            JOIN catalogue.terms term ON term.field = known.field AND term.code = known.code
                AND (known.category IS NULL OR term.category = known.category)
            CROSS JOIN LATERAL unnest(known.words) AS listed (word);

            REVOKE INSERT, UPDATE, DELETE, TRUNCATE ON catalogue.search_words FROM business_app;
            """);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "search_words",
            schema: "catalogue");

        migrationBuilder.DropColumn(
            name: "search_notes",
            schema: "catalogue",
            table: "listing_revisions");

        migrationBuilder.DropColumn(
            name: "search_title",
            schema: "catalogue",
            table: "listing_revisions");

        migrationBuilder.DropColumn(
            name: "first_published_at",
            schema: "catalogue",
            table: "products");

        migrationBuilder.Sql("DROP FUNCTION catalogue.search_form(text);");
    }
}
