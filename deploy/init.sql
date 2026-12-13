CREATE TABLE IF NOT EXISTS "__EFMigrationsHistory" (
    "MigrationId" character varying(150) NOT NULL,
    "ProductVersion" character varying(32) NOT NULL,
    CONSTRAINT "PK___EFMigrationsHistory" PRIMARY KEY ("MigrationId")
);

START TRANSACTION;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261010031658_InitialSchema') THEN
    CREATE TABLE sys_tenant (
        id uuid NOT NULL,
        name character varying(100) NOT NULL,
        code character varying(64) NOT NULL,
        status boolean NOT NULL,
        expire_time timestamp with time zone,
        permission_version bigint NOT NULL DEFAULT 1,
        created_at timestamp with time zone NOT NULL DEFAULT (now()),
        updated_at timestamp with time zone NOT NULL DEFAULT (now()),
        CONSTRAINT "PK_sys_tenant" PRIMARY KEY (id)
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261010031658_InitialSchema') THEN
    CREATE TABLE sys_audit_log (
        id bigint GENERATED ALWAYS AS IDENTITY,
        user_id uuid,
        method character varying(16) NOT NULL,
        endpoint character varying(512) NOT NULL,
        parameters jsonb NOT NULL,
        ip character varying(64) NOT NULL,
        trace_id character varying(64) NOT NULL,
        result integer NOT NULL,
        duration_ms bigint NOT NULL,
        execution_logs text,
        tenant_id uuid NOT NULL,
        created_at timestamp with time zone NOT NULL DEFAULT (now()),
        CONSTRAINT "PK_sys_audit_log" PRIMARY KEY (id),
        CONSTRAINT "FK_sys_audit_log_sys_tenant_tenant_id" FOREIGN KEY (tenant_id) REFERENCES sys_tenant (id) ON DELETE RESTRICT
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261010031658_InitialSchema') THEN
    CREATE TABLE sys_menu (
        id uuid NOT NULL,
        parent_id uuid,
        name character varying(100) NOT NULL,
        type integer NOT NULL,
        path character varying(256),
        component character varying(256),
        permission_code character varying(128),
        sort integer NOT NULL,
        visible boolean NOT NULL,
        status boolean NOT NULL,
        tenant_id uuid NOT NULL,
        created_at timestamp with time zone NOT NULL DEFAULT (now()),
        updated_at timestamp with time zone NOT NULL DEFAULT (now()),
        version bigint NOT NULL DEFAULT 1,
        CONSTRAINT "PK_sys_menu" PRIMARY KEY (id),
        CONSTRAINT "AK_sys_menu_tenant_id_id" UNIQUE (tenant_id, id),
        CONSTRAINT "FK_sys_menu_sys_menu_tenant_id_parent_id" FOREIGN KEY (tenant_id, parent_id) REFERENCES sys_menu (tenant_id, id) ON DELETE RESTRICT,
        CONSTRAINT "FK_sys_menu_sys_tenant_tenant_id" FOREIGN KEY (tenant_id) REFERENCES sys_tenant (id) ON DELETE RESTRICT
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261010031658_InitialSchema') THEN
    CREATE TABLE sys_organization (
        id uuid NOT NULL,
        name character varying(100) NOT NULL,
        code character varying(64) NOT NULL,
        status boolean NOT NULL,
        tenant_id uuid NOT NULL,
        created_at timestamp with time zone NOT NULL DEFAULT (now()),
        updated_at timestamp with time zone NOT NULL DEFAULT (now()),
        version bigint NOT NULL DEFAULT 1,
        CONSTRAINT "PK_sys_organization" PRIMARY KEY (id),
        CONSTRAINT "AK_sys_organization_tenant_id_id" UNIQUE (tenant_id, id),
        CONSTRAINT "FK_sys_organization_sys_tenant_tenant_id" FOREIGN KEY (tenant_id) REFERENCES sys_tenant (id) ON DELETE RESTRICT
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261010031658_InitialSchema') THEN
    CREATE TABLE sys_post (
        id uuid NOT NULL,
        name character varying(100) NOT NULL,
        code character varying(64) NOT NULL,
        sort integer NOT NULL,
        status boolean NOT NULL,
        tenant_id uuid NOT NULL,
        created_at timestamp with time zone NOT NULL DEFAULT (now()),
        updated_at timestamp with time zone NOT NULL DEFAULT (now()),
        version bigint NOT NULL DEFAULT 1,
        CONSTRAINT "PK_sys_post" PRIMARY KEY (id),
        CONSTRAINT "AK_sys_post_tenant_id_id" UNIQUE (tenant_id, id),
        CONSTRAINT "FK_sys_post_sys_tenant_tenant_id" FOREIGN KEY (tenant_id) REFERENCES sys_tenant (id) ON DELETE RESTRICT
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261010031658_InitialSchema') THEN
    CREATE TABLE sys_role (
        id uuid NOT NULL,
        name character varying(100) NOT NULL,
        code character varying(64) NOT NULL,
        type integer NOT NULL,
        status boolean NOT NULL,
        tenant_id uuid NOT NULL,
        created_at timestamp with time zone NOT NULL DEFAULT (now()),
        updated_at timestamp with time zone NOT NULL DEFAULT (now()),
        version bigint NOT NULL DEFAULT 1,
        CONSTRAINT "PK_sys_role" PRIMARY KEY (id),
        CONSTRAINT "AK_sys_role_tenant_id_id" UNIQUE (tenant_id, id),
        CONSTRAINT "FK_sys_role_sys_tenant_tenant_id" FOREIGN KEY (tenant_id) REFERENCES sys_tenant (id) ON DELETE RESTRICT
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261010031658_InitialSchema') THEN
    CREATE TABLE sys_data_scope (
        id uuid NOT NULL,
        role_id uuid NOT NULL,
        scope_type integer NOT NULL,
        tenant_id uuid NOT NULL,
        created_at timestamp with time zone NOT NULL DEFAULT (now()),
        updated_at timestamp with time zone NOT NULL DEFAULT (now()),
        version bigint NOT NULL DEFAULT 1,
        CONSTRAINT "PK_sys_data_scope" PRIMARY KEY (id),
        CONSTRAINT "AK_sys_data_scope_tenant_id_id" UNIQUE (tenant_id, id),
        CONSTRAINT "FK_sys_data_scope_sys_role_tenant_id_role_id" FOREIGN KEY (tenant_id, role_id) REFERENCES sys_role (tenant_id, id) ON DELETE CASCADE,
        CONSTRAINT "FK_sys_data_scope_sys_tenant_tenant_id" FOREIGN KEY (tenant_id) REFERENCES sys_tenant (id) ON DELETE RESTRICT
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261010031658_InitialSchema') THEN
    CREATE TABLE sys_role_menus (
        tenant_id uuid NOT NULL,
        role_id uuid NOT NULL,
        menu_id uuid NOT NULL,
        CONSTRAINT "PK_sys_role_menus" PRIMARY KEY (tenant_id, role_id, menu_id),
        CONSTRAINT "FK_sys_role_menus_sys_menu_tenant_id_menu_id" FOREIGN KEY (tenant_id, menu_id) REFERENCES sys_menu (tenant_id, id) ON DELETE RESTRICT,
        CONSTRAINT "FK_sys_role_menus_sys_role_tenant_id_role_id" FOREIGN KEY (tenant_id, role_id) REFERENCES sys_role (tenant_id, id) ON DELETE CASCADE
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261010031658_InitialSchema') THEN
    CREATE TABLE sys_dept (
        id uuid NOT NULL,
        organization_id uuid NOT NULL,
        parent_id uuid,
        name character varying(100) NOT NULL,
        tree_path character varying(4000) NOT NULL,
        leader_id uuid,
        sort integer NOT NULL,
        status boolean NOT NULL,
        tenant_id uuid NOT NULL,
        created_at timestamp with time zone NOT NULL DEFAULT (now()),
        updated_at timestamp with time zone NOT NULL DEFAULT (now()),
        version bigint NOT NULL DEFAULT 1,
        CONSTRAINT "PK_sys_dept" PRIMARY KEY (id),
        CONSTRAINT "AK_sys_dept_tenant_id_id" UNIQUE (tenant_id, id),
        CONSTRAINT "AK_sys_dept_tenant_id_organization_id_id" UNIQUE (tenant_id, organization_id, id),
        CONSTRAINT "FK_sys_dept_sys_dept_tenant_id_organization_id_parent_id" FOREIGN KEY (tenant_id, organization_id, parent_id) REFERENCES sys_dept (tenant_id, organization_id, id) ON DELETE RESTRICT,
        CONSTRAINT "FK_sys_dept_sys_organization_tenant_id_organization_id" FOREIGN KEY (tenant_id, organization_id) REFERENCES sys_organization (tenant_id, id) ON DELETE RESTRICT,
        CONSTRAINT "FK_sys_dept_sys_tenant_tenant_id" FOREIGN KEY (tenant_id) REFERENCES sys_tenant (id) ON DELETE RESTRICT
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261010031658_InitialSchema') THEN
    CREATE TABLE sys_role_depts (
        tenant_id uuid NOT NULL,
        role_id uuid NOT NULL,
        dept_id uuid NOT NULL,
        CONSTRAINT "PK_sys_role_depts" PRIMARY KEY (tenant_id, role_id, dept_id),
        CONSTRAINT "FK_sys_role_depts_sys_dept_tenant_id_dept_id" FOREIGN KEY (tenant_id, dept_id) REFERENCES sys_dept (tenant_id, id) ON DELETE RESTRICT,
        CONSTRAINT "FK_sys_role_depts_sys_role_tenant_id_role_id" FOREIGN KEY (tenant_id, role_id) REFERENCES sys_role (tenant_id, id) ON DELETE CASCADE
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261010031658_InitialSchema') THEN
    CREATE TABLE sys_user (
        id uuid NOT NULL,
        dept_id uuid NOT NULL,
        username character varying(64) NOT NULL,
        password_hash character varying(256) NOT NULL,
        nickname character varying(100) NOT NULL,
        email character varying(254),
        mobile character varying(32),
        status boolean NOT NULL,
        security_stamp uuid NOT NULL,
        tenant_id uuid NOT NULL,
        created_at timestamp with time zone NOT NULL DEFAULT (now()),
        updated_at timestamp with time zone NOT NULL DEFAULT (now()),
        version bigint NOT NULL DEFAULT 1,
        CONSTRAINT "PK_sys_user" PRIMARY KEY (id),
        CONSTRAINT "AK_sys_user_tenant_id_id" UNIQUE (tenant_id, id),
        CONSTRAINT "FK_sys_user_sys_dept_tenant_id_dept_id" FOREIGN KEY (tenant_id, dept_id) REFERENCES sys_dept (tenant_id, id) ON DELETE RESTRICT,
        CONSTRAINT "FK_sys_user_sys_tenant_tenant_id" FOREIGN KEY (tenant_id) REFERENCES sys_tenant (id) ON DELETE RESTRICT
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261010031658_InitialSchema') THEN
    CREATE TABLE sys_user_depts (
        tenant_id uuid NOT NULL,
        user_id uuid NOT NULL,
        dept_id uuid NOT NULL,
        CONSTRAINT "PK_sys_user_depts" PRIMARY KEY (tenant_id, user_id, dept_id),
        CONSTRAINT "FK_sys_user_depts_sys_dept_tenant_id_dept_id" FOREIGN KEY (tenant_id, dept_id) REFERENCES sys_dept (tenant_id, id) ON DELETE RESTRICT,
        CONSTRAINT "FK_sys_user_depts_sys_user_tenant_id_user_id" FOREIGN KEY (tenant_id, user_id) REFERENCES sys_user (tenant_id, id) ON DELETE CASCADE
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261010031658_InitialSchema') THEN
    CREATE TABLE sys_user_posts (
        tenant_id uuid NOT NULL,
        user_id uuid NOT NULL,
        post_id uuid NOT NULL,
        CONSTRAINT "PK_sys_user_posts" PRIMARY KEY (tenant_id, user_id, post_id),
        CONSTRAINT "FK_sys_user_posts_sys_post_tenant_id_post_id" FOREIGN KEY (tenant_id, post_id) REFERENCES sys_post (tenant_id, id) ON DELETE RESTRICT,
        CONSTRAINT "FK_sys_user_posts_sys_user_tenant_id_user_id" FOREIGN KEY (tenant_id, user_id) REFERENCES sys_user (tenant_id, id) ON DELETE CASCADE
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261010031658_InitialSchema') THEN
    CREATE TABLE sys_user_roles (
        tenant_id uuid NOT NULL,
        user_id uuid NOT NULL,
        role_id uuid NOT NULL,
        CONSTRAINT "PK_sys_user_roles" PRIMARY KEY (tenant_id, user_id, role_id),
        CONSTRAINT "FK_sys_user_roles_sys_role_tenant_id_role_id" FOREIGN KEY (tenant_id, role_id) REFERENCES sys_role (tenant_id, id) ON DELETE RESTRICT,
        CONSTRAINT "FK_sys_user_roles_sys_user_tenant_id_user_id" FOREIGN KEY (tenant_id, user_id) REFERENCES sys_user (tenant_id, id) ON DELETE CASCADE
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261010031658_InitialSchema') THEN
    CREATE INDEX "IX_sys_audit_log_tenant_id_created_at" ON sys_audit_log (tenant_id, created_at);
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261010031658_InitialSchema') THEN
    CREATE UNIQUE INDEX "IX_sys_data_scope_tenant_id_role_id" ON sys_data_scope (tenant_id, role_id);
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261010031658_InitialSchema') THEN
    CREATE INDEX "IX_sys_dept_tenant_id_leader_id" ON sys_dept (tenant_id, leader_id);
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261010031658_InitialSchema') THEN
    CREATE INDEX "IX_sys_dept_tenant_id_organization_id_parent_id" ON sys_dept (tenant_id, organization_id, parent_id);
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261010031658_InitialSchema') THEN
    CREATE INDEX "IX_sys_dept_tenant_id_parent_id" ON sys_dept (tenant_id, parent_id);
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261010031658_InitialSchema') THEN
    CREATE INDEX "IX_sys_menu_tenant_id_parent_id" ON sys_menu (tenant_id, parent_id);
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261010031658_InitialSchema') THEN
    CREATE UNIQUE INDEX "IX_sys_organization_tenant_id_code" ON sys_organization (tenant_id, code);
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261010031658_InitialSchema') THEN
    CREATE UNIQUE INDEX "IX_sys_post_tenant_id_code" ON sys_post (tenant_id, code);
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261010031658_InitialSchema') THEN
    CREATE UNIQUE INDEX "IX_sys_role_tenant_id_code" ON sys_role (tenant_id, code);
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261010031658_InitialSchema') THEN
    CREATE INDEX "IX_sys_role_depts_tenant_id_dept_id" ON sys_role_depts (tenant_id, dept_id);
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261010031658_InitialSchema') THEN
    CREATE INDEX "IX_sys_role_menus_tenant_id_menu_id" ON sys_role_menus (tenant_id, menu_id);
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261010031658_InitialSchema') THEN
    CREATE UNIQUE INDEX "IX_sys_tenant_code" ON sys_tenant (code);
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261010031658_InitialSchema') THEN
    CREATE INDEX "IX_sys_user_tenant_id_dept_id" ON sys_user (tenant_id, dept_id);
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261010031658_InitialSchema') THEN
    CREATE UNIQUE INDEX "IX_sys_user_tenant_id_username" ON sys_user (tenant_id, username);
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261010031658_InitialSchema') THEN
    CREATE INDEX "IX_sys_user_depts_tenant_id_dept_id" ON sys_user_depts (tenant_id, dept_id);
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261010031658_InitialSchema') THEN
    CREATE INDEX "IX_sys_user_posts_tenant_id_post_id" ON sys_user_posts (tenant_id, post_id);
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261010031658_InitialSchema') THEN
    CREATE INDEX "IX_sys_user_roles_tenant_id_role_id" ON sys_user_roles (tenant_id, role_id);
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261010031658_InitialSchema') THEN
    ALTER TABLE sys_dept ADD CONSTRAINT "FK_sys_dept_sys_user_tenant_id_leader_id" FOREIGN KEY (tenant_id, leader_id) REFERENCES sys_user (tenant_id, id) ON DELETE RESTRICT;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261010031658_InitialSchema') THEN
    INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
    VALUES ('20261010031658_InitialSchema', '10.0.12');
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261123120000_AddInventoryModule') THEN
    CREATE TABLE IF NOT EXISTS mod_inventory_item (
        id uuid NOT NULL,
        tenant_id uuid NOT NULL,
        sku character varying(64) NOT NULL,
        name character varying(100) NOT NULL,
        quantity integer NOT NULL,
        unit_price numeric(18,2) NOT NULL,
        dept_id uuid NOT NULL,
        created_by uuid NOT NULL,
        status boolean NOT NULL DEFAULT true,
        version bigint NOT NULL DEFAULT 1,
        created_at timestamp with time zone NOT NULL DEFAULT (now()),
        updated_at timestamp with time zone NOT NULL DEFAULT (now()),
        CONSTRAINT "PK_mod_inventory_item" PRIMARY KEY (tenant_id, id)
    );
    CREATE UNIQUE INDEX IF NOT EXISTS "IX_mod_inventory_item_tenant_id_sku" ON mod_inventory_item (tenant_id, sku);
    CREATE INDEX IF NOT EXISTS "IX_mod_inventory_item_tenant_id_dept_id" ON mod_inventory_item (tenant_id, dept_id);
    CREATE INDEX IF NOT EXISTS "IX_mod_inventory_item_tenant_id_created_by" ON mod_inventory_item (tenant_id, created_by);

    INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
    VALUES ('20261123120000_AddInventoryModule', '10.0.12');
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261208101000_AddUserProfileFields') THEN
    ALTER TABLE sys_user ADD COLUMN IF NOT EXISTS avatar character varying(512);
    ALTER TABLE sys_user ADD COLUMN IF NOT EXISTS gender integer NOT NULL DEFAULT 0;

    INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
    VALUES ('20261208101000_AddUserProfileFields', '10.0.12');
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261212171000_AddMarketingActivities') THEN
    CREATE TABLE IF NOT EXISTS shop_seckill_manger (
        id uuid NOT NULL,
        tenant_id uuid NOT NULL,
        name character varying(64) NOT NULL,
        start_time integer NOT NULL,
        end_time integer NOT NULL,
        img character varying(512) NOT NULL DEFAULT '',
        silder_imgs character varying(2000) NOT NULL DEFAULT '',
        sort integer NOT NULL DEFAULT 0,
        status boolean NOT NULL DEFAULT true,
        is_del boolean NOT NULL DEFAULT false,
        version bigint NOT NULL DEFAULT 1,
        created_at timestamp with time zone NOT NULL DEFAULT (now()),
        updated_at timestamp with time zone NOT NULL DEFAULT (now()),
        CONSTRAINT "PK_shop_seckill_manger" PRIMARY KEY (tenant_id, id)
    );
    CREATE INDEX IF NOT EXISTS "IX_shop_seckill_manger_tenant_id_status_is_del" ON shop_seckill_manger (tenant_id, status, is_del);

    CREATE TABLE IF NOT EXISTS shop_seckill (
        id uuid NOT NULL,
        tenant_id uuid NOT NULL,
        product_id uuid NOT NULL,
        time_id uuid NOT NULL,
        title character varying(128) NOT NULL,
        info character varying(255) NOT NULL DEFAULT '',
        image character varying(512) NOT NULL,
        images character varying(2000) NOT NULL DEFAULT '[]',
        price numeric(18,2) NOT NULL,
        ot_price numeric(18,2) NOT NULL,
        cost numeric(18,2) NOT NULL,
        stock integer NOT NULL,
        sales integer NOT NULL DEFAULT 0,
        quota integer NOT NULL DEFAULT 0,
        num integer NOT NULL DEFAULT 1,
        start_time timestamp with time zone NOT NULL,
        stop_time timestamp with time zone NOT NULL,
        status boolean NOT NULL DEFAULT true,
        sort integer NOT NULL DEFAULT 0,
        description text NOT NULL DEFAULT '',
        is_del boolean NOT NULL DEFAULT false,
        version bigint NOT NULL DEFAULT 1,
        created_at timestamp with time zone NOT NULL DEFAULT (now()),
        updated_at timestamp with time zone NOT NULL DEFAULT (now()),
        CONSTRAINT "PK_shop_seckill" PRIMARY KEY (tenant_id, id)
    );
    CREATE INDEX IF NOT EXISTS "IX_shop_seckill_tenant_id_time_id_status_is_del" ON shop_seckill (tenant_id, time_id, status, is_del);

    CREATE TABLE IF NOT EXISTS shop_combination (
        id uuid NOT NULL,
        tenant_id uuid NOT NULL,
        product_id uuid NOT NULL,
        title character varying(128) NOT NULL,
        info character varying(255) NOT NULL DEFAULT '',
        image character varying(512) NOT NULL,
        images character varying(2000) NOT NULL DEFAULT '[]',
        price numeric(18,2) NOT NULL,
        ot_price numeric(18,2) NOT NULL,
        cost numeric(18,2) NOT NULL,
        stock integer NOT NULL,
        sales integer NOT NULL DEFAULT 0,
        people integer NOT NULL DEFAULT 2,
        effective_time integer NOT NULL DEFAULT 24,
        start_time timestamp with time zone NOT NULL,
        stop_time timestamp with time zone NOT NULL,
        is_host boolean NOT NULL DEFAULT false,
        is_show boolean NOT NULL DEFAULT true,
        is_del boolean NOT NULL DEFAULT false,
        sort integer NOT NULL DEFAULT 0,
        description text NOT NULL DEFAULT '',
        version bigint NOT NULL DEFAULT 1,
        created_at timestamp with time zone NOT NULL DEFAULT (now()),
        updated_at timestamp with time zone NOT NULL DEFAULT (now()),
        CONSTRAINT "PK_shop_combination" PRIMARY KEY (tenant_id, id)
    );
    CREATE INDEX IF NOT EXISTS "IX_shop_combination_tenant_id_is_show_is_del" ON shop_combination (tenant_id, is_show, is_del);

    CREATE TABLE IF NOT EXISTS shop_pink (
        id uuid NOT NULL,
        tenant_id uuid NOT NULL,
        cid uuid NOT NULL,
        uid uuid NOT NULL,
        nickname character varying(64) NOT NULL DEFAULT '',
        avatar character varying(512) NOT NULL DEFAULT '',
        order_id character varying(64) NOT NULL DEFAULT '',
        total_num integer NOT NULL DEFAULT 1,
        total_price numeric(18,2) NOT NULL,
        people integer NOT NULL DEFAULT 2,
        k_id uuid NOT NULL,
        start_time timestamp with time zone NOT NULL,
        stop_time timestamp with time zone NOT NULL,
        status integer NOT NULL DEFAULT 1,
        is_refund boolean NOT NULL DEFAULT false,
        version bigint NOT NULL DEFAULT 1,
        created_at timestamp with time zone NOT NULL DEFAULT (now()),
        updated_at timestamp with time zone NOT NULL DEFAULT (now()),
        CONSTRAINT "PK_shop_pink" PRIMARY KEY (tenant_id, id)
    );
    CREATE INDEX IF NOT EXISTS "IX_shop_pink_tenant_id_cid_status" ON shop_pink (tenant_id, cid, status);

    CREATE TABLE IF NOT EXISTS shop_bargain (
        id uuid NOT NULL,
        tenant_id uuid NOT NULL,
        product_id uuid NOT NULL,
        title character varying(128) NOT NULL,
        info character varying(255) NOT NULL DEFAULT '',
        image character varying(512) NOT NULL,
        images character varying(2000) NOT NULL DEFAULT '[]',
        price numeric(18,2) NOT NULL,
        min_price numeric(18,2) NOT NULL,
        bargain_max_price numeric(18,2) NOT NULL,
        bargain_min_price numeric(18,2) NOT NULL,
        bargain_num integer NOT NULL DEFAULT 5,
        stock integer NOT NULL,
        sales integer NOT NULL DEFAULT 0,
        start_time timestamp with time zone NOT NULL,
        stop_time timestamp with time zone NOT NULL,
        status boolean NOT NULL DEFAULT true,
        sort integer NOT NULL DEFAULT 0,
        rule text NOT NULL DEFAULT '',
        description text NOT NULL DEFAULT '',
        is_del boolean NOT NULL DEFAULT false,
        version bigint NOT NULL DEFAULT 1,
        created_at timestamp with time zone NOT NULL DEFAULT (now()),
        updated_at timestamp with time zone NOT NULL DEFAULT (now()),
        CONSTRAINT "PK_shop_bargain" PRIMARY KEY (tenant_id, id)
    );
    CREATE INDEX IF NOT EXISTS "IX_shop_bargain_tenant_id_status_is_del" ON shop_bargain (tenant_id, status, is_del);

    CREATE TABLE IF NOT EXISTS shop_bargain_user (
        id uuid NOT NULL,
        tenant_id uuid NOT NULL,
        bargain_id uuid NOT NULL,
        uid uuid NOT NULL,
        bargain_price numeric(18,2) NOT NULL,
        bargain_price_min numeric(18,2) NOT NULL,
        price numeric(18,2) NOT NULL DEFAULT 0,
        status integer NOT NULL DEFAULT 1,
        version bigint NOT NULL DEFAULT 1,
        created_at timestamp with time zone NOT NULL DEFAULT (now()),
        updated_at timestamp with time zone NOT NULL DEFAULT (now()),
        CONSTRAINT "PK_shop_bargain_user" PRIMARY KEY (tenant_id, id)
    );
    CREATE INDEX IF NOT EXISTS "IX_shop_bargain_user_tenant_id_bargain_id_uid" ON shop_bargain_user (tenant_id, bargain_id, uid);

    CREATE TABLE IF NOT EXISTS shop_bargain_user_help (
        id uuid NOT NULL,
        tenant_id uuid NOT NULL,
        bargain_id uuid NOT NULL,
        bargain_user_id uuid NOT NULL,
        uid uuid NOT NULL,
        nickname character varying(64) NOT NULL DEFAULT '',
        avatar character varying(512) NOT NULL DEFAULT '',
        price numeric(18,2) NOT NULL,
        version bigint NOT NULL DEFAULT 1,
        created_at timestamp with time zone NOT NULL DEFAULT (now()),
        updated_at timestamp with time zone NOT NULL DEFAULT (now()),
        CONSTRAINT "PK_shop_bargain_user_help" PRIMARY KEY (tenant_id, id)
    );
    CREATE INDEX IF NOT EXISTS "IX_shop_bargain_user_help_tenant_id_bargain_user_id" ON shop_bargain_user_help (tenant_id, bargain_user_id);

    INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
    VALUES ('20261212171000_AddMarketingActivities', '10.0.12');
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261212175500_AddMenuIcon') THEN
    ALTER TABLE sys_menu ADD COLUMN IF NOT EXISTS icon character varying(64);

    INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
    VALUES ('20261212175500_AddMenuIcon', '10.0.12');
    END IF;
END $EF$;
COMMIT;

