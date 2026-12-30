-- Runs once, when PostgreSQL starts with an empty data directory. Passwords come from the container environment.
\set ON_ERROR_STOP on
\getenv business_migrator_password BUSINESS_MIGRATOR_PASSWORD
\getenv business_app_password BUSINESS_APP_PASSWORD
\getenv business_worker_password BUSINESS_WORKER_PASSWORD
\getenv cms_migrator_password CMS_MIGRATOR_PASSWORD
\getenv cms_app_password CMS_APP_PASSWORD

CREATE ROLE business_migrator LOGIN PASSWORD :'business_migrator_password';
CREATE ROLE business_app LOGIN PASSWORD :'business_app_password';
-- The background worker. As a member of business_app it has the same rights and the same limits on every table.
-- Two workers of 10 connections each can overlap while a new version replaces an old one.
CREATE ROLE business_worker LOGIN PASSWORD :'business_worker_password' CONNECTION LIMIT 20 IN ROLE business_app;
CREATE ROLE cms_migrator LOGIN PASSWORD :'cms_migrator_password';
-- Two CMS processes of 10 connections each can overlap while a new version replaces an old one.
CREATE ROLE cms_app LOGIN PASSWORD :'cms_app_password' CONNECTION LIMIT 20;

CREATE DATABASE businessdb;
CREATE DATABASE cmsdb OWNER cms_migrator;

-- PUBLIC can connect to a new database and create temporary tables in it by default.
REVOKE ALL ON DATABASE businessdb, cmsdb FROM PUBLIC;
GRANT CONNECT, CREATE ON DATABASE businessdb TO business_migrator;
GRANT CONNECT ON DATABASE businessdb TO business_app;
GRANT CONNECT ON DATABASE cmsdb TO cms_app;

\connect businessdb

-- Every schema, table and sequence that a migration creates later is usable, but not changeable, by the API.
ALTER DEFAULT PRIVILEGES FOR ROLE business_migrator GRANT USAGE ON SCHEMAS TO business_app;
ALTER DEFAULT PRIVILEGES FOR ROLE business_migrator GRANT SELECT, INSERT, UPDATE, DELETE ON TABLES TO business_app;
ALTER DEFAULT PRIVILEGES FOR ROLE business_migrator GRANT USAGE, SELECT ON SEQUENCES TO business_app;

\connect cmsdb

-- The CMS can use, but not change, what its own migrations create.
ALTER DEFAULT PRIVILEGES FOR ROLE cms_migrator GRANT SELECT, INSERT, UPDATE, DELETE ON TABLES TO cms_app;
ALTER DEFAULT PRIVILEGES FOR ROLE cms_migrator GRANT USAGE, SELECT ON SEQUENCES TO cms_app;
