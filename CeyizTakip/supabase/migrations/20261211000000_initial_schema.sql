-- =====================================================================
-- Çeyiz Takip — ilk şema
-- Tablolar, updated_at trigger'ları, RLS politikaları,
-- create_couple / join_couple fonksiyonları ve Realtime ayarı.
-- Supabase SQL Editor'de veya `supabase db push` ile çalıştırılır.
-- =====================================================================

-- API'ye açılmayan yardımcı fonksiyonlar için şema.
-- (Supabase yalnızca 'public' şemasını REST/RPC olarak dışarı açar.)
create schema if not exists private;
revoke all on schema private from public, anon;
grant usage on schema private to authenticated;

-- ---------------------------------------------------------------------
-- 1) Tablolar
-- ---------------------------------------------------------------------

create table public.profiles (
    id           uuid primary key references auth.users (id) on delete cascade,
    display_name text not null default '',
    created_at   timestamptz not null default now()
);

create table public.couples (
    id           uuid primary key default gen_random_uuid(),
    name         text not null default '',
    wedding_date date,
    total_budget numeric(12,2) not null default 0 check (total_budget >= 0),
    invite_code  text not null unique check (invite_code ~ '^[A-Z0-9]{6}$'),
    created_by   uuid not null references auth.users (id),
    created_at   timestamptz not null default now(),
    updated_at   timestamptz not null default now()
);

create table public.couple_members (
    couple_id uuid not null references public.couples (id) on delete cascade,
    user_id   uuid not null references auth.users (id) on delete cascade,
    role      text not null check (role in ('owner', 'partner')),
    joined_at timestamptz not null default now(),
    primary key (couple_id, user_id)
);
create index couple_members_user_idx on public.couple_members (user_id);
create index couples_created_by_idx  on public.couples (created_by);

create table public.categories (
    id         uuid primary key default gen_random_uuid(),
    couple_id  uuid not null references public.couples (id) on delete cascade,
    name       text not null,
    icon       text,
    sort_order int  not null default 0,
    updated_at timestamptz not null default now(),
    deleted_at timestamptz,
    unique (id, couple_id)   -- items'taki bileşik FK için
);
create index categories_couple_idx on public.categories (couple_id);

create table public.items (
    id              uuid primary key default gen_random_uuid(),
    couple_id       uuid not null references public.couples (id) on delete cascade,
    category_id     uuid,
    name            text not null,
    quantity        int  not null default 1 check (quantity > 0),
    estimated_price numeric(12,2) check (estimated_price >= 0),
    actual_price    numeric(12,2) check (actual_price >= 0),
    status          text not null default 'to_buy' check (status in ('to_buy', 'bought')),
    priority        text not null default 'normal' check (priority in ('high', 'normal', 'low')),
    needed_by       date,
    note            text,
    created_by      uuid not null default auth.uid() references auth.users (id),
    updated_by      uuid references auth.users (id),
    created_at      timestamptz not null default now(),
    updated_at      timestamptz not null default now(),
    deleted_at      timestamptz,
    -- Ürünün kategorisi aynı çifte ait olmalı
    foreign key (category_id, couple_id) references public.categories (id, couple_id)
);
create index items_couple_updated_idx on public.items (couple_id, updated_at);
-- Yabancı anahtar indeksleri (JOIN ve ON DELETE CASCADE hızlı olsun)
create index items_category_idx   on public.items (category_id, couple_id);
create index items_created_by_idx on public.items (created_by);
create index items_updated_by_idx on public.items (updated_by);

-- ---------------------------------------------------------------------
-- 2) updated_at trigger'ı (son yazan kazanır)
-- ---------------------------------------------------------------------

create function public.set_updated_at()
returns trigger
language plpgsql
set search_path = ''
as $$
begin
    new.updated_at := now();
    return new;
end;
$$;

create function public.set_item_audit()
returns trigger
language plpgsql
set search_path = ''
as $$
begin
    new.updated_at := now();
    new.updated_by := coalesce(auth.uid(), new.updated_by);
    if tg_op = 'UPDATE' then
        -- oluşturma bilgileri değiştirilemez
        new.created_by := old.created_by;
        new.created_at := old.created_at;
    end if;
    return new;
end;
$$;

create trigger couples_updated_at    before update on public.couples
    for each row execute function public.set_updated_at();
create trigger categories_updated_at before update on public.categories
    for each row execute function public.set_updated_at();
create trigger items_audit           before insert or update on public.items
    for each row execute function public.set_item_audit();

-- ---------------------------------------------------------------------
-- 3) Yeni kullanıcıya otomatik profil
-- ---------------------------------------------------------------------

create function private.handle_new_user()
returns trigger
language plpgsql
security definer
set search_path = ''
as $$
begin
    insert into public.profiles (id, display_name)
    values (new.id, coalesce(new.raw_user_meta_data ->> 'display_name', ''));
    return new;
end;
$$;

create trigger on_auth_user_created
    after insert on auth.users
    for each row execute function private.handle_new_user();

-- ---------------------------------------------------------------------
-- 4) Yardımcı: giriş yapan kullanıcının üyesi olduğu çeyizler
--    security definer: couple_members üzerindeki RLS'nin kendini
--    sonsuz döngüye sokmasını önler.
--    Politikalarda `couple_id in (select private.user_couple_ids())`
--    biçiminde kullanılır: sorgu başına bir kez çalışır, satır başına değil.
-- ---------------------------------------------------------------------

create function private.user_couple_ids()
returns setof uuid
language sql
stable
security definer
set search_path = ''
as $$
    select couple_id from public.couple_members
    where user_id = (select auth.uid());
$$;

revoke execute on function private.user_couple_ids() from public, anon;
grant  execute on function private.user_couple_ids() to authenticated;

-- ---------------------------------------------------------------------
-- 5) Row Level Security
-- ---------------------------------------------------------------------

alter table public.profiles       enable row level security;
alter table public.couples        enable row level security;
alter table public.couple_members enable row level security;
alter table public.categories     enable row level security;
alter table public.items          enable row level security;

-- profiles: kendi profilin + eşinin profili okunur, yalnız kendi profilin güncellenir
create policy profiles_select on public.profiles for select to authenticated
    using (
        id = (select auth.uid())
        or id in (
            select m.user_id from public.couple_members m
            where m.couple_id in (select private.user_couple_ids())
        )
    );
create policy profiles_update on public.profiles for update to authenticated
    using (id = (select auth.uid()))
    with check (id = (select auth.uid()));

-- couples: üyeler okur ve günceller. Ekleme create_couple ile, silme yok.
create policy couples_select on public.couples for select to authenticated
    using (id in (select private.user_couple_ids()));
create policy couples_update on public.couples for update to authenticated
    using (id in (select private.user_couple_ids()))
    with check (id in (select private.user_couple_ids()));

-- couple_members: yalnızca okunur. Ekleme create_couple / join_couple ile.
create policy couple_members_select on public.couple_members for select to authenticated
    using (couple_id in (select private.user_couple_ids()));

-- categories ve items: üyeler okur, ekler, günceller. Silme = deleted_at doldurmak.
create policy categories_select on public.categories for select to authenticated
    using (couple_id in (select private.user_couple_ids()));
create policy categories_insert on public.categories for insert to authenticated
    with check (couple_id in (select private.user_couple_ids()));
create policy categories_update on public.categories for update to authenticated
    using (couple_id in (select private.user_couple_ids()))
    with check (couple_id in (select private.user_couple_ids()));

create policy items_select on public.items for select to authenticated
    using (couple_id in (select private.user_couple_ids()));
create policy items_insert on public.items for insert to authenticated
    with check (couple_id in (select private.user_couple_ids()) and created_by = (select auth.uid()));
create policy items_update on public.items for update to authenticated
    using (couple_id in (select private.user_couple_ids()))
    with check (couple_id in (select private.user_couple_ids()));

-- Data API yetkileri: açıkça ver (Supabase otomatik yetkiyi kaldırıyor).
-- anon (giriş yapmamış) hiçbir tabloya erişemez. Silme yok (yumuşak silme).
revoke all on public.profiles, public.couples, public.couple_members,
              public.categories, public.items from anon, authenticated;

grant select, update (display_name)                  on public.profiles       to authenticated;
-- Davet kodu ve çift kimliği uygulamadan değiştirilemez
grant select, update (name, wedding_date, total_budget) on public.couples     to authenticated;
grant select                                         on public.couple_members to authenticated;
grant select, insert, update                         on public.categories     to authenticated;
grant select, insert, update                         on public.items          to authenticated;
-- Sunucu tarafı yönetim işleri için (anahtar asla uygulamaya girmez)
grant all on public.profiles, public.couples, public.couple_members,
             public.categories, public.items to service_role;

-- ---------------------------------------------------------------------
-- 6) create_couple: yeni çeyiz oluşturur, çağıranı 'owner' yapar
-- ---------------------------------------------------------------------

create function public.create_couple(
    p_name text default '',
    p_wedding_date date default null,
    p_total_budget numeric default 0
)
returns public.couples
language plpgsql
security definer
set search_path = ''
as $$
declare
    v_uid    uuid := (select auth.uid());
    v_code   text;
    v_couple public.couples;
    -- Karışabilecek karakterler (0/O, 1/I) yok
    v_chars  constant text := 'ABCDEFGHJKLMNPQRSTUVWXYZ23456789';
begin
    if v_uid is null then
        raise exception 'Giriş yapılmamış' using errcode = '28000';
    end if;

    if exists (select 1 from public.couple_members where user_id = v_uid) then
        raise exception 'Zaten bir çeyize üyesiniz' using errcode = 'P0001';
    end if;

    loop
        select string_agg(substr(v_chars, 1 + floor(random() * length(v_chars))::int, 1), '')
          into v_code
          from generate_series(1, 6);
        exit when not exists (select 1 from public.couples where invite_code = v_code);
    end loop;

    insert into public.couples (name, wedding_date, total_budget, invite_code, created_by)
    values (coalesce(p_name, ''), p_wedding_date, coalesce(p_total_budget, 0), v_code, v_uid)
    returning * into v_couple;

    insert into public.couple_members (couple_id, user_id, role)
    values (v_couple.id, v_uid, 'owner');

    return v_couple;
end;
$$;

-- ---------------------------------------------------------------------
-- 7) join_couple: davet koduyla katılma (en fazla 2 üye)
-- ---------------------------------------------------------------------

create function public.join_couple(code text)
returns public.couples
language plpgsql
security definer
set search_path = ''
as $$
declare
    v_uid    uuid := (select auth.uid());
    v_couple public.couples;
    v_count  int;
begin
    if v_uid is null then
        raise exception 'Giriş yapılmamış' using errcode = '28000';
    end if;

    -- Satırı kilitle: iki kişi aynı anda katılmaya çalışırsa sırayla işlenir
    select * into v_couple
      from public.couples
     where invite_code = upper(trim(code))
       for update;

    if not found then
        raise exception 'Davet kodu geçersiz' using errcode = 'P0002';
    end if;

    if exists (select 1 from public.couple_members
               where couple_id = v_couple.id and user_id = v_uid) then
        return v_couple;   -- zaten üye: sorun yok
    end if;

    if exists (select 1 from public.couple_members where user_id = v_uid) then
        raise exception 'Zaten başka bir çeyize üyesiniz' using errcode = 'P0001';
    end if;

    select count(*) into v_count from public.couple_members where couple_id = v_couple.id;
    if v_count >= 2 then
        raise exception 'Bu çeyiz dolu (en fazla 2 kişi)' using errcode = 'P0001';
    end if;

    insert into public.couple_members (couple_id, user_id, role)
    values (v_couple.id, v_uid, 'partner');

    return v_couple;
end;
$$;

-- Fonksiyonları yalnızca giriş yapmış kullanıcılar çağırabilir
revoke execute on function public.create_couple(text, date, numeric) from public, anon;
revoke execute on function public.join_couple(text)                  from public, anon;
revoke execute on function private.handle_new_user()                 from public, anon, authenticated;
grant  execute on function public.create_couple(text, date, numeric) to authenticated;
grant  execute on function public.join_couple(text)                  to authenticated;

-- ---------------------------------------------------------------------
-- 8) Realtime: canlı eşitleme için yayına ekle
-- ---------------------------------------------------------------------

alter publication supabase_realtime add table public.couples, public.categories, public.items;
