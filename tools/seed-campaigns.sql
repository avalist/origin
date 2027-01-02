begin;
-- The versions, tastes and images that visitors see now. One that is missing leaves its campaign out.
create temporary table wanted as
select c.type, c.brand, c.products, c.days, c.text, story.image_id, story.image_alt,
    -- Starts like the other IDs of the seed, so that a later run finds it.
    overlay(gen_random_uuid()::text placing '5eed2027' from 1 for 8)::uuid as id,
    (now() at time zone 'Asia/Bangkok')::date - c.started as first_day,
    now() - (c.started + 2) * interval '1 day' as sent
from jsonb_to_recordset(:campaigns) as c(type text, brand uuid, products uuid[], started int, days int, text text)
left join lateral (
    select (block->>'imageId')::uuid as image_id, block->>'imageAlt' as image_alt
    from content.storefronts s
    join content.publications p on p.brand_id = s.brand_id and p.id = s.acknowledged_publication_id
    join content.storefront_versions v on v.brand_id = p.brand_id and v.id = p.version_id
    cross join lateral jsonb_array_elements(v.content->'blocks') as block
    where s.brand_id = c.brand and block->>'type' = 'story' and block->>'imageId' is not null
    limit 1) story on c.type = 'brand_spotlight';

create temporary table wanted_products as
select w.brand, w.id as campaign, named.product, named.position - 1 as position, r.id as revision, r.category, t.code as taste
from wanted w cross join lateral unnest(w.products) with ordinality as named(product, position)
left join catalogue.listing_revisions r
    on r.brand_id = w.brand and r.product_id = named.product and r.status = 'published'
left join catalogue.terms t on t.id = r.primary_taste;

delete from wanted w where (w.type = 'brand_spotlight' and w.image_id is null)
    or exists (select from wanted_products p where p.campaign = w.id and p.taste is null);

-- Created and opened, so this is the second version. It still takes requests. Left out if no product joins.
create temporary table season as
select overlay(gen_random_uuid()::text placing '5eed2027' from 1 for 8)::uuid as id, s.name, s.text, s."limit", s.days,
    (now() at time zone 'Asia/Bangkok')::date - s.started as first_day, now() - (s.started + 2) * interval '1 day' as approved
from jsonb_to_record(:season) as s(name text, text text, started int, days int, "limit" int)
where exists (select from wanted where type = 'seasonal_collection');
insert into campaigns.seasons(id, name, text, first_day, last_day, last_request_day, product_limit, status, version,
    first_approved_at, created_at, updated_at)
select id, name, text, first_day, first_day + days - 1, first_day + days - 1, "limit", 'open', 2,
    approved, approved - interval '1 day', approved - interval '1 day' from season;

-- Created, sent and approved, so this is the third version. No account belongs to the operator.
insert into campaigns.campaigns(brand_id, id, type, status, version, text, image_id, image_alt, first_day, days,
    season_id, first_sent_at, sent_at, created_at, updated_at)
select brand, id, type, 'approved', 3, text, image_id, image_alt, first_day, days,
    case type when 'seasonal_collection' then (select s.id from season s) end, sent, sent, sent, sent from wanted;
insert into campaigns.campaign_products(brand_id, campaign_id, product_id, position, revision_id, category, taste)
select p.brand, p.campaign, p.product, p.position, p.revision, p.category, p.taste
from wanted_products p join wanted w on w.id = p.campaign;
insert into campaigns.decisions(brand_id, id, campaign_id, campaign_version, decision, decided_by, decided_at)
select brand, gen_random_uuid(), id, 2, 'approved', gen_random_uuid(), sent from wanted;
select count(*) from wanted;
commit;
