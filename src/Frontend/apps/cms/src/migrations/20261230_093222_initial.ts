import { MigrateUpArgs, MigrateDownArgs, sql } from '@payloadcms/db-postgres'

export async function up({ db, payload, req }: MigrateUpArgs): Promise<void> {
  await db.execute(sql`
   CREATE TYPE "public"."enum_storefront_contents_status" AS ENUM('draft', 'published');
  CREATE TYPE "public"."enum__storefront_contents_v_version_status" AS ENUM('draft', 'published');
  CREATE TABLE "services" (
  	"id" uuid PRIMARY KEY DEFAULT gen_random_uuid() NOT NULL,
  	"updated_at" timestamp(3) with time zone DEFAULT now() NOT NULL,
  	"created_at" timestamp(3) with time zone DEFAULT now() NOT NULL
  );
  
  CREATE TABLE "storefront_contents" (
  	"id" uuid PRIMARY KEY DEFAULT gen_random_uuid() NOT NULL,
  	"brand_id" varchar,
  	"save_id" varchar,
  	"schema_version" numeric,
  	"theme_palette" varchar,
  	"theme_logo_image_id" varchar,
  	"theme_banner_image_id" varchar,
  	"blocks" jsonb,
  	"updated_at" timestamp(3) with time zone DEFAULT now() NOT NULL,
  	"created_at" timestamp(3) with time zone DEFAULT now() NOT NULL,
  	"_status" "enum_storefront_contents_status" DEFAULT 'draft'
  );
  
  CREATE TABLE "_storefront_contents_v" (
  	"id" uuid PRIMARY KEY DEFAULT gen_random_uuid() NOT NULL,
  	"parent_id" uuid,
  	"version_brand_id" varchar,
  	"version_save_id" varchar,
  	"version_schema_version" numeric,
  	"version_theme_palette" varchar,
  	"version_theme_logo_image_id" varchar,
  	"version_theme_banner_image_id" varchar,
  	"version_blocks" jsonb,
  	"version_updated_at" timestamp(3) with time zone,
  	"version_created_at" timestamp(3) with time zone,
  	"version__status" "enum__storefront_contents_v_version_status" DEFAULT 'draft',
  	"created_at" timestamp(3) with time zone DEFAULT now() NOT NULL,
  	"updated_at" timestamp(3) with time zone DEFAULT now() NOT NULL,
  	"latest" boolean
  );
  
  CREATE TABLE "payload_kv" (
  	"id" uuid PRIMARY KEY DEFAULT gen_random_uuid() NOT NULL,
  	"key" varchar NOT NULL,
  	"data" jsonb NOT NULL
  );
  
  CREATE TABLE "payload_preferences" (
  	"id" uuid PRIMARY KEY DEFAULT gen_random_uuid() NOT NULL,
  	"key" varchar,
  	"value" jsonb,
  	"updated_at" timestamp(3) with time zone DEFAULT now() NOT NULL,
  	"created_at" timestamp(3) with time zone DEFAULT now() NOT NULL
  );
  
  CREATE TABLE "payload_preferences_rels" (
  	"id" serial PRIMARY KEY NOT NULL,
  	"order" integer,
  	"parent_id" uuid NOT NULL,
  	"path" varchar NOT NULL,
  	"services_id" uuid
  );
  
  CREATE TABLE "payload_migrations" (
  	"id" uuid PRIMARY KEY DEFAULT gen_random_uuid() NOT NULL,
  	"name" varchar,
  	"batch" numeric,
  	"updated_at" timestamp(3) with time zone DEFAULT now() NOT NULL,
  	"created_at" timestamp(3) with time zone DEFAULT now() NOT NULL
  );
  
  ALTER TABLE "_storefront_contents_v" ADD CONSTRAINT "_storefront_contents_v_parent_id_storefront_contents_id_fk" FOREIGN KEY ("parent_id") REFERENCES "public"."storefront_contents"("id") ON DELETE set null ON UPDATE no action;
  ALTER TABLE "payload_preferences_rels" ADD CONSTRAINT "payload_preferences_rels_parent_fk" FOREIGN KEY ("parent_id") REFERENCES "public"."payload_preferences"("id") ON DELETE cascade ON UPDATE no action;
  ALTER TABLE "payload_preferences_rels" ADD CONSTRAINT "payload_preferences_rels_services_fk" FOREIGN KEY ("services_id") REFERENCES "public"."services"("id") ON DELETE cascade ON UPDATE no action;
  CREATE INDEX "services_updated_at_idx" ON "services" USING btree ("updated_at");
  CREATE INDEX "services_created_at_idx" ON "services" USING btree ("created_at");
  CREATE UNIQUE INDEX "storefront_contents_brand_id_idx" ON "storefront_contents" USING btree ("brand_id");
  CREATE INDEX "storefront_contents_updated_at_idx" ON "storefront_contents" USING btree ("updated_at");
  CREATE INDEX "storefront_contents_created_at_idx" ON "storefront_contents" USING btree ("created_at");
  CREATE INDEX "storefront_contents__status_idx" ON "storefront_contents" USING btree ("_status");
  CREATE INDEX "_storefront_contents_v_parent_idx" ON "_storefront_contents_v" USING btree ("parent_id");
  CREATE INDEX "_storefront_contents_v_version_version_brand_id_idx" ON "_storefront_contents_v" USING btree ("version_brand_id");
  CREATE INDEX "_storefront_contents_v_version_version_updated_at_idx" ON "_storefront_contents_v" USING btree ("version_updated_at");
  CREATE INDEX "_storefront_contents_v_version_version_created_at_idx" ON "_storefront_contents_v" USING btree ("version_created_at");
  CREATE INDEX "_storefront_contents_v_version_version__status_idx" ON "_storefront_contents_v" USING btree ("version__status");
  CREATE INDEX "_storefront_contents_v_created_at_idx" ON "_storefront_contents_v" USING btree ("created_at");
  CREATE INDEX "_storefront_contents_v_updated_at_idx" ON "_storefront_contents_v" USING btree ("updated_at");
  CREATE INDEX "_storefront_contents_v_latest_idx" ON "_storefront_contents_v" USING btree ("latest");
  CREATE UNIQUE INDEX "payload_kv_key_idx" ON "payload_kv" USING btree ("key");
  CREATE INDEX "payload_preferences_key_idx" ON "payload_preferences" USING btree ("key");
  CREATE INDEX "payload_preferences_updated_at_idx" ON "payload_preferences" USING btree ("updated_at");
  CREATE INDEX "payload_preferences_created_at_idx" ON "payload_preferences" USING btree ("created_at");
  CREATE INDEX "payload_preferences_rels_order_idx" ON "payload_preferences_rels" USING btree ("order");
  CREATE INDEX "payload_preferences_rels_parent_idx" ON "payload_preferences_rels" USING btree ("parent_id");
  CREATE INDEX "payload_preferences_rels_path_idx" ON "payload_preferences_rels" USING btree ("path");
  CREATE INDEX "payload_preferences_rels_services_id_idx" ON "payload_preferences_rels" USING btree ("services_id");
  CREATE INDEX "payload_migrations_updated_at_idx" ON "payload_migrations" USING btree ("updated_at");
  CREATE INDEX "payload_migrations_created_at_idx" ON "payload_migrations" USING btree ("created_at");`)
}

export async function down({ db, payload, req }: MigrateDownArgs): Promise<void> {
  await db.execute(sql`
   DROP TABLE "services" CASCADE;
  DROP TABLE "storefront_contents" CASCADE;
  DROP TABLE "_storefront_contents_v" CASCADE;
  DROP TABLE "payload_kv" CASCADE;
  DROP TABLE "payload_preferences" CASCADE;
  DROP TABLE "payload_preferences_rels" CASCADE;
  DROP TABLE "payload_migrations" CASCADE;
  DROP TYPE "public"."enum_storefront_contents_status";
  DROP TYPE "public"."enum__storefront_contents_v_version_status";`)
}
