-- =====================================================================
-- Kurulum ekranı: complete_setup
-- Düğün tarihi + bütçeyi kaydeder ve şablondan seçilen kategori/ürünleri
-- TEK işlemde ekler. Yarıda kalırsa hiçbiri yazılmaz (tekrar denemek güvenli).
--
-- "Kurulum tamam" = couples.wedding_date dolu. Uygulama açılışta buna bakar.
--
-- security invoker: çağıranın yetkileri ve RLS politikaları geçerlidir,
-- yani yalnızca üyesi olduğu çeyize yazabilir. Ek yetki gerekmez.
-- =====================================================================

create function public.complete_setup(
    p_couple_id    uuid,
    p_wedding_date date,
    p_total_budget numeric default 0,
    -- [{ "id", "name", "icon", "sort_order" }]
    p_categories   jsonb default '[]'::jsonb,
    -- [{ "id", "category_id", "name", "quantity", "priority" }]
    p_items        jsonb default '[]'::jsonb
)
returns public.couples
language plpgsql
security invoker
set search_path = ''
as $$
declare
    v_couple public.couples;
begin
    if (select auth.uid()) is null then
        raise exception 'Giriş yapılmamış' using errcode = '28000';
    end if;

    if p_wedding_date is null then
        raise exception 'Düğün tarihi gerekli' using errcode = 'P0001';
    end if;

    if coalesce(p_total_budget, 0) < 0 then
        raise exception 'Bütçe negatif olamaz' using errcode = 'P0001';
    end if;

    -- Satırı kilitle: iki eş aynı anda kurulum yaparsa ikincisi birincinin bitmesini bekler.
    -- RLS sayesinde üye olmayan kullanıcı satırı hiç göremez.
    select * into v_couple
      from public.couples
     where id = p_couple_id
       for update;

    if not found then
        raise exception 'Çeyiz bulunamadı' using errcode = 'P0002';
    end if;

    -- Eşi kurulumu zaten bitirdiyse ikinci kez ürün eklenmesin.
    if v_couple.wedding_date is not null then
        return v_couple;
    end if;

    insert into public.categories (id, couple_id, name, icon, sort_order)
    select c.id, p_couple_id, c.name, c.icon, coalesce(c.sort_order, 0)
      from jsonb_to_recordset(p_categories) as c(id uuid, name text, icon text, sort_order int);

    -- created_by / updated_by / tarih alanları varsayılan değer ve trigger ile dolar
    insert into public.items (id, couple_id, category_id, name, quantity, priority)
    select i.id, p_couple_id, i.category_id, i.name,
           coalesce(i.quantity, 1), coalesce(i.priority, 'normal')
      from jsonb_to_recordset(p_items) as i(id uuid, category_id uuid, name text, quantity int, priority text);

    update public.couples
       set wedding_date = p_wedding_date,
           total_budget = coalesce(p_total_budget, 0)
     where id = p_couple_id
    returning * into v_couple;

    return v_couple;
end;
$$;

revoke execute on function public.complete_setup(uuid, date, numeric, jsonb, jsonb) from public, anon;
grant  execute on function public.complete_setup(uuid, date, numeric, jsonb, jsonb) to authenticated;
