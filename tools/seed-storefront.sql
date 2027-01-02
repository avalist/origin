begin;
create temporary table shops as
select *, gen_random_uuid() as owner_id, gen_random_uuid() as reviewer,
    gen_random_uuid() as acceptance, gen_random_uuid() as submission,
    gen_random_uuid() as page, gen_random_uuid() as publication,
    now() - interval '130 days' as created
from jsonb_to_recordset(:brands) as b(brand uuid, slug text, name text, place text, category text, content jsonb, fingerprint text, channel uuid, address text, pictures jsonb);

insert into seller.brands(id,name,categories,created_at,version,last_active_on,slug)
select brand,name,array[category],created,1,current_date,slug from shops;

-- Synthetic actors only. No account, login or operator privileges are created.
insert into seller.agreement_acceptances(id,brand_id,agreement_version,fingerprint,account_id,accepted_at)
select acceptance,brand,1,'64ec9193d35aedbe16c80113da452da5c5e72186d8435c28ea01f7fefc622cc6',owner_id,created from shops;

insert into seller.submissions(id,brand_id,number,status,seller_type,legal_name,categories,roles,
    address_line,subdistrict,district,province,postal_code,full_address_is_public,contact_name,contact_email,
    contact_phone,public_name,public_email,content_rights_confirmed,checklist_version,acceptance_id,
    submitted_by,submitted_at,decided_by,decided_at,version)
select submission,brand,1,'approved','person',name,array[category],'{maker}',
    '1 ถนนตัวอย่าง','ในเมือง','เมือง',place,'00000',false,name,slug||'@example.test',
    '0000000000',name,slug||'@example.test',true,1,acceptance,owner_id,created,reviewer,created,2 from shops;

insert into seller.approvals(id,brand_id,submission_id,approved_by,started_at)
select gen_random_uuid(),brand,submission,reviewer,created from shops;

insert into seller.channels(id,brand_id,type,address,version,created_at)
select channel,brand,'website',address,1,created from shops;

create temporary table items as
select p.*, s.name, s.owner_id, s.reviewer, now() - age * interval '1 day' as published
from jsonb_to_recordset(:products) as p(brand uuid, product uuid, image uuid, revision uuid, small uuid, large uuid,
    category text, title text, description text, notes text, age int, key text, terms jsonb, cacao int,
    grams int[], price int, more numeric, availability text)
join shops s using (brand);

create temporary table item_terms as
select i.brand, i.product, wanted.field, t.id, t.version
from items i cross join lateral jsonb_each_text(i.terms) wanted(field, code)
left join catalogue.terms t on (t.category,t.field,t.code,t.retired)=(i.category,wanted.field,wanted.code,false);

do $$
begin
    if exists (select from item_terms where id is null) then
        raise exception 'Expected all default terms to be active';
    end if;
end $$;

-- The fields of AttributesV1, such as CacaoOrigin for cacao_origin.
create temporary table seeded as
select i.*, v.taste_id, v.tag_id, v.format_id, jsonb_build_object('Version',1,'Category',category,'Values',
    v.attributes || case when cacao is null then '{}' else jsonb_build_object('CacaoPercentage',cacao) end) as attributes
from items i cross join lateral (
    select (array_agg(id) filter (where field='taste'))[1] as taste_id,
        (array_agg(id) filter (where field='tag'))[1] as tag_id,
        (array_agg(id) filter (where field='format'))[1] as format_id,
        jsonb_object_agg(replace(initcap(replace(field,'_',' ')),' ',''), id)
            filter (where field not in ('taste','tag','format')) as attributes
    from item_terms t where t.brand=i.brand and t.product=i.product) v;

insert into catalogue.products(brand_id,id,category,first_published_at,on_sale)
select brand,product,category,published,availability='available' from seeded;
insert into catalogue.drafts(brand_id,product_id,title,description,attributes,version,updated_at,notes,primary_taste,cover_image_id)
select brand,product,title,description,attributes,3,published,notes,taste_id,image from seeded;
insert into catalogue.images(brand_id,product_id,id,object_key,content_type,rights_confirmed_by,rights_confirmed_at,state,position)
select brand,product,image,key,'image/png',owner_id,published,'Active',0 from seeded;
insert into catalogue.draft_tags(brand_id,product_id,term_id) select brand,product,tag_id from seeded;
insert into catalogue.draft_tastes(brand_id,product_id,term_id) select brand,product,taste_id from seeded;
insert into catalogue.variants(brand_id,product_id,id,grams,format,satang,availability)
select brand,product,small,grams[1],format_id,price*100,availability from seeded
union all
select brand,product,large,grams[2],format_id,round(price*more)*100,availability from seeded;

insert into catalogue.listing_revisions(brand_id,product_id,id,number,draft_version,brand_name,category,title,
    description,notes,attributes,primary_taste,cover_image_id,submitted_by,submitted_at,status,
    decided_by,decided_at,version,needs_review,passed_at,review_at,review_cause,offers_version)
select brand,product,revision,1,3,name,category,title,description,notes,attributes,taste_id,image,owner_id,published,
    'published',reviewer,published,2,false,published,published,'first_product',1 from seeded;
insert into catalogue.revision_images(brand_id,product_id,revision_id,image_id,position)
select brand,product,revision,image,0 from seeded;
insert into catalogue.revision_terms(brand_id,product_id,revision_id,term_id,term_version)
select brand,product,revision,t.id,t.version from seeded join item_terms t using (brand,product);
insert into catalogue.revision_variants(brand_id,product_id,revision_id,id,grams,format,satang,availability)
select brand,product,revision,v.id,v.grams,v.format,v.satang,v.availability
from seeded join catalogue.variants v on v.brand_id=brand and v.product_id=product;
insert into catalogue.revision_offers(brand_id,product_id,revision_id,variant_id,satang,availability)
select brand,product,revision,v.id,v.satang,v.availability
from seeded join catalogue.variants v on v.brand_id=brand and v.product_id=product;

insert into content.images(brand_id,id,object_key,content_type,rights_confirmed_by,rights_confirmed_at,state)
select brand,p.id,p.key,p.type,owner_id,now(),'Active' from shops, jsonb_to_recordset(pictures) as p(id uuid, key text, type text);
insert into content.storefront_versions(brand_id,id,number,save_id,content_hash,schema_version,saved_by,saved_at,content)
select brand,page,1,gen_random_uuid(),fingerprint,1,owner_id,now(),content from shops;
insert into content.version_images(brand_id,version_id,image_id)
select brand,page,p.id from shops, jsonb_to_recordset(pictures) as p(id uuid);
insert into content.publications(brand_id,id,version_id,generation,status,requested_by,requested_at,finished_at)
select brand,publication,page,1,'acknowledged',owner_id,now(),now() from shops;
insert into content.storefronts(brand_id,version,current_version_id,acknowledged_publication_id,publication_generation,updated_at)
select brand,2,page,publication,1,now() from shops;
