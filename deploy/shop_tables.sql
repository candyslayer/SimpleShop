CREATE TABLE IF NOT EXISTS shop_article (
    id uuid NOT NULL,
    category_id uuid NOT NULL,
    title character varying(256) NOT NULL,
    author character varying(64) NOT NULL,
    image_input character varying(512) NOT NULL,
    synopsis character varying(512) NOT NULL,
    content text NOT NULL,
    visit integer NOT NULL,
    sort integer NOT NULL,
    is_hot boolean NOT NULL,
    is_banner boolean NOT NULL,
    status boolean NOT NULL,
    tenant_id uuid NOT NULL,
    created_at timestamp with time zone NOT NULL DEFAULT (now()),
    updated_at timestamp with time zone NOT NULL DEFAULT (now()),
    version bigint NOT NULL DEFAULT 1,
    CONSTRAINT "PK_shop_article" PRIMARY KEY (id),
    CONSTRAINT "AK_shop_article_tenant_id_id" UNIQUE (tenant_id, id)
);



CREATE TABLE IF NOT EXISTS shop_article_category (
    id uuid NOT NULL,
    name character varying(64) NOT NULL,
    sort integer NOT NULL,
    status boolean NOT NULL,
    tenant_id uuid NOT NULL,
    created_at timestamp with time zone NOT NULL DEFAULT (now()),
    updated_at timestamp with time zone NOT NULL DEFAULT (now()),
    version bigint NOT NULL DEFAULT 1,
    CONSTRAINT "PK_shop_article_category" PRIMARY KEY (id),
    CONSTRAINT "AK_shop_article_category_tenant_id_id" UNIQUE (tenant_id, id)
);



CREATE TABLE IF NOT EXISTS shop_cart (
    id uuid NOT NULL,
    user_id uuid NOT NULL,
    type character varying(32) NOT NULL,
    product_id uuid NOT NULL,
    product_attr_unique character varying(64) NOT NULL,
    cart_num integer NOT NULL,
    is_new boolean NOT NULL,
    status boolean NOT NULL,
    tenant_id uuid NOT NULL,
    created_at timestamp with time zone NOT NULL DEFAULT (now()),
    updated_at timestamp with time zone NOT NULL DEFAULT (now()),
    version bigint NOT NULL DEFAULT 1,
    CONSTRAINT "PK_shop_cart" PRIMARY KEY (id),
    CONSTRAINT "AK_shop_cart_tenant_id_id" UNIQUE (tenant_id, id)
);



CREATE TABLE IF NOT EXISTS shop_category (
    id uuid NOT NULL,
    parent_id uuid,
    name character varying(64) NOT NULL,
    type integer NOT NULL,
    url character varying(256) NOT NULL,
    extra character varying(1024) NOT NULL,
    status boolean NOT NULL,
    sort integer NOT NULL,
    tenant_id uuid NOT NULL,
    created_at timestamp with time zone NOT NULL DEFAULT (now()),
    updated_at timestamp with time zone NOT NULL DEFAULT (now()),
    version bigint NOT NULL DEFAULT 1,
    CONSTRAINT "PK_shop_category" PRIMARY KEY (id),
    CONSTRAINT "AK_shop_category_tenant_id_id" UNIQUE (tenant_id, id)
);



CREATE TABLE IF NOT EXISTS shop_coupon (
    id uuid NOT NULL,
    name character varying(64) NOT NULL,
    money numeric(18,2) NOT NULL,
    is_limited boolean NOT NULL,
    total integer NOT NULL,
    last_total integer NOT NULL,
    use_type integer NOT NULL,
    primary_key character varying(255) NOT NULL,
    min_price numeric(18,2) NOT NULL,
    receive_start_time timestamp with time zone NOT NULL,
    receive_end_time timestamp with time zone,
    is_fixed_time boolean NOT NULL,
    use_start_time timestamp with time zone,
    use_end_time timestamp with time zone,
    day integer NOT NULL,
    type integer NOT NULL,
    sort integer NOT NULL,
    status boolean NOT NULL,
    is_del boolean NOT NULL,
    tenant_id uuid NOT NULL,
    created_at timestamp with time zone NOT NULL DEFAULT (now()),
    updated_at timestamp with time zone NOT NULL DEFAULT (now()),
    version bigint NOT NULL DEFAULT 1,
    CONSTRAINT "PK_shop_coupon" PRIMARY KEY (id),
    CONSTRAINT "AK_shop_coupon_tenant_id_id" UNIQUE (tenant_id, id)
);



CREATE TABLE IF NOT EXISTS shop_coupon_user (
    id uuid NOT NULL,
    coupon_id uuid NOT NULL,
    user_id uuid NOT NULL,
    name character varying(64) NOT NULL,
    money numeric(18,2) NOT NULL,
    min_price numeric(18,2) NOT NULL,
    type character varying(32) NOT NULL,
    status integer NOT NULL,
    start_time timestamp with time zone,
    end_time timestamp with time zone,
    use_time timestamp with time zone,
    use_type integer NOT NULL,
    primary_key character varying(255) NOT NULL,
    tenant_id uuid NOT NULL,
    created_at timestamp with time zone NOT NULL DEFAULT (now()),
    updated_at timestamp with time zone NOT NULL DEFAULT (now()),
    version bigint NOT NULL DEFAULT 1,
    CONSTRAINT "PK_shop_coupon_user" PRIMARY KEY (id),
    CONSTRAINT "AK_shop_coupon_user_tenant_id_id" UNIQUE (tenant_id, id)
);



CREATE TABLE IF NOT EXISTS shop_express (
    id uuid NOT NULL,
    code character varying(64) NOT NULL,
    name character varying(64) NOT NULL,
    sort integer NOT NULL,
    is_show boolean NOT NULL,
    tenant_id uuid NOT NULL,
    created_at timestamp with time zone NOT NULL DEFAULT (now()),
    updated_at timestamp with time zone NOT NULL DEFAULT (now()),
    version bigint NOT NULL DEFAULT 1,
    CONSTRAINT "PK_shop_express" PRIMARY KEY (id),
    CONSTRAINT "AK_shop_express_tenant_id_id" UNIQUE (tenant_id, id)
);



CREATE TABLE IF NOT EXISTS shop_order (
    id uuid NOT NULL,
    order_no character varying(64) NOT NULL,
    user_id uuid NOT NULL,
    real_name character varying(64) NOT NULL,
    user_phone character varying(32) NOT NULL,
    user_address character varying(256) NOT NULL,
    freight_price numeric(18,2) NOT NULL,
    total_num integer NOT NULL,
    total_price numeric(18,2) NOT NULL,
    total_postage numeric(18,2) NOT NULL,
    pay_price numeric(18,2) NOT NULL,
    pay_postage numeric(18,2) NOT NULL,
    deduction_price numeric(18,2) NOT NULL,
    coupon_id uuid,
    coupon_price numeric(18,2) NOT NULL,
    paid boolean NOT NULL,
    pay_time timestamp with time zone,
    pay_type character varying(32) NOT NULL,
    status integer NOT NULL,
    refund_status integer NOT NULL,
    refund_reason_wap_img character varying(2048),
    refund_reason_wap_explain character varying(256),
    refund_reason_wap character varying(256),
    refund_reason_time timestamp with time zone,
    refund_price numeric(18,2) NOT NULL,
    delivery_name character varying(64),
    delivery_type character varying(32),
    delivery_id character varying(64),
    delivery_code character varying(64),
    gain_integral integer NOT NULL,
    use_integral integer NOT NULL,
    mark character varying(512) NOT NULL,
    is_del boolean NOT NULL,
    cost numeric(18,2) NOT NULL,
    shipping_type integer NOT NULL,
    verify_code character varying(32) NOT NULL,
    pro_total_price numeric(18,2) NOT NULL,
    tenant_id uuid NOT NULL,
    created_at timestamp with time zone NOT NULL DEFAULT (now()),
    updated_at timestamp with time zone NOT NULL DEFAULT (now()),
    version bigint NOT NULL DEFAULT 1,
    CONSTRAINT "PK_shop_order" PRIMARY KEY (id),
    CONSTRAINT "AK_shop_order_tenant_id_id" UNIQUE (tenant_id, id)
);



CREATE TABLE IF NOT EXISTS shop_order_info (
    id uuid NOT NULL,
    order_id uuid NOT NULL,
    order_no character varying(64) NOT NULL,
    product_id uuid NOT NULL,
    unique_key character varying(64) NOT NULL,
    product_name character varying(128) NOT NULL,
    image character varying(256) NOT NULL,
    sku character varying(128) NOT NULL,
    price numeric(18,2) NOT NULL,
    pay_num integer NOT NULL,
    give_integral integer NOT NULL,
    is_reply boolean NOT NULL,
    vip_price numeric(18,2) NOT NULL,
    tenant_id uuid NOT NULL,
    created_at timestamp with time zone NOT NULL DEFAULT (now()),
    updated_at timestamp with time zone NOT NULL DEFAULT (now()),
    version bigint NOT NULL DEFAULT 1,
    CONSTRAINT "PK_shop_order_info" PRIMARY KEY (id),
    CONSTRAINT "AK_shop_order_info_tenant_id_id" UNIQUE (tenant_id, id)
);



CREATE TABLE IF NOT EXISTS shop_order_status (
    id uuid NOT NULL,
    order_id uuid NOT NULL,
    change_type character varying(64) NOT NULL,
    change_message character varying(256) NOT NULL,
    tenant_id uuid NOT NULL,
    created_at timestamp with time zone NOT NULL DEFAULT (now()),
    updated_at timestamp with time zone NOT NULL DEFAULT (now()),
    version bigint NOT NULL DEFAULT 1,
    CONSTRAINT "PK_shop_order_status" PRIMARY KEY (id),
    CONSTRAINT "AK_shop_order_status_tenant_id_id" UNIQUE (tenant_id, id)
);



CREATE TABLE IF NOT EXISTS shop_product (
    id uuid NOT NULL,
    image character varying(256) NOT NULL,
    slider_image character varying(2048) NOT NULL,
    store_name character varying(128) NOT NULL,
    store_info character varying(256) NOT NULL,
    keyword character varying(256) NOT NULL,
    bar_code character varying(32) NOT NULL,
    category_id uuid NOT NULL,
    price numeric(18,2) NOT NULL,
    vip_price numeric(18,2) NOT NULL,
    ot_price numeric(18,2) NOT NULL,
    postage numeric(18,2) NOT NULL,
    unit_name character varying(32) NOT NULL,
    sort integer NOT NULL,
    sales integer NOT NULL,
    stock integer NOT NULL,
    is_show boolean NOT NULL,
    is_hot boolean NOT NULL,
    is_benefit boolean NOT NULL,
    is_best boolean NOT NULL,
    is_new boolean NOT NULL,
    is_postage boolean NOT NULL,
    is_del boolean NOT NULL,
    give_integral integer NOT NULL,
    cost numeric(18,2) NOT NULL,
    is_good boolean NOT NULL,
    ficti integer NOT NULL,
    browse integer NOT NULL,
    video_link character varying(256) NOT NULL,
    spec_type integer NOT NULL,
    description text NOT NULL,
    tenant_id uuid NOT NULL,
    created_at timestamp with time zone NOT NULL DEFAULT (now()),
    updated_at timestamp with time zone NOT NULL DEFAULT (now()),
    version bigint NOT NULL DEFAULT 1,
    CONSTRAINT "PK_shop_product" PRIMARY KEY (id),
    CONSTRAINT "AK_shop_product_tenant_id_id" UNIQUE (tenant_id, id)
);



CREATE TABLE IF NOT EXISTS shop_product_attr (
    id uuid NOT NULL,
    product_id uuid NOT NULL,
    attr_name character varying(64) NOT NULL,
    attr_values character varying(512) NOT NULL,
    type integer NOT NULL,
    tenant_id uuid NOT NULL,
    created_at timestamp with time zone NOT NULL DEFAULT (now()),
    updated_at timestamp with time zone NOT NULL DEFAULT (now()),
    version bigint NOT NULL DEFAULT 1,
    CONSTRAINT "PK_shop_product_attr" PRIMARY KEY (id),
    CONSTRAINT "AK_shop_product_attr_tenant_id_id" UNIQUE (tenant_id, id)
);



CREATE TABLE IF NOT EXISTS shop_product_attr_value (
    id uuid NOT NULL,
    product_id uuid NOT NULL,
    suk character varying(128) NOT NULL,
    stock integer NOT NULL,
    sales integer NOT NULL,
    price numeric(18,2) NOT NULL,
    image character varying(256) NOT NULL,
    unique_key character varying(64) NOT NULL,
    cost numeric(18,2) NOT NULL,
    bar_code character varying(32) NOT NULL,
    ot_price numeric(18,2) NOT NULL,
    weight numeric(18,2) NOT NULL,
    volume numeric(18,2) NOT NULL,
    type integer NOT NULL,
    is_del boolean NOT NULL,
    tenant_id uuid NOT NULL,
    created_at timestamp with time zone NOT NULL DEFAULT (now()),
    updated_at timestamp with time zone NOT NULL DEFAULT (now()),
    version bigint NOT NULL DEFAULT 1,
    CONSTRAINT "PK_shop_product_attr_value" PRIMARY KEY (id),
    CONSTRAINT "AK_shop_product_attr_value_tenant_id_id" UNIQUE (tenant_id, id)
);



CREATE TABLE IF NOT EXISTS shop_product_relation (
    id uuid NOT NULL,
    user_id uuid NOT NULL,
    product_id uuid NOT NULL,
    type character varying(32) NOT NULL,
    category character varying(32) NOT NULL,
    tenant_id uuid NOT NULL,
    created_at timestamp with time zone NOT NULL DEFAULT (now()),
    updated_at timestamp with time zone NOT NULL DEFAULT (now()),
    version bigint NOT NULL DEFAULT 1,
    CONSTRAINT "PK_shop_product_relation" PRIMARY KEY (id),
    CONSTRAINT "AK_shop_product_relation_tenant_id_id" UNIQUE (tenant_id, id)
);



CREATE TABLE IF NOT EXISTS shop_product_reply (
    id uuid NOT NULL,
    user_id uuid NOT NULL,
    order_id uuid NOT NULL,
    unique_key character varying(64) NOT NULL,
    product_id uuid NOT NULL,
    reply_type character varying(32) NOT NULL,
    product_score integer NOT NULL,
    service_score integer NOT NULL,
    comment character varying(512) NOT NULL,
    pics character varying(2048) NOT NULL,
    merchant_reply_content character varying(512),
    merchant_reply_time timestamp with time zone,
    is_del boolean NOT NULL,
    is_reply boolean NOT NULL,
    nickname character varying(64) NOT NULL,
    avatar character varying(256) NOT NULL,
    sku character varying(128) NOT NULL,
    tenant_id uuid NOT NULL,
    created_at timestamp with time zone NOT NULL DEFAULT (now()),
    updated_at timestamp with time zone NOT NULL DEFAULT (now()),
    version bigint NOT NULL DEFAULT 1,
    CONSTRAINT "PK_shop_product_reply" PRIMARY KEY (id),
    CONSTRAINT "AK_shop_product_reply_tenant_id_id" UNIQUE (tenant_id, id)
);



CREATE TABLE IF NOT EXISTS shop_product_rule (
    id uuid NOT NULL,
    rule_name character varying(64) NOT NULL,
    rule_value character varying(4096) NOT NULL,
    tenant_id uuid NOT NULL,
    created_at timestamp with time zone NOT NULL DEFAULT (now()),
    updated_at timestamp with time zone NOT NULL DEFAULT (now()),
    version bigint NOT NULL DEFAULT 1,
    CONSTRAINT "PK_shop_product_rule" PRIMARY KEY (id),
    CONSTRAINT "AK_shop_product_rule_tenant_id_id" UNIQUE (tenant_id, id)
);



CREATE TABLE IF NOT EXISTS shop_service_message (
    id uuid NOT NULL,
    from_uid uuid NOT NULL,
    to_uid uuid NOT NULL,
    msn character varying(1024) NOT NULL,
    msn_type integer NOT NULL,
    tenant_id uuid NOT NULL,
    created_at timestamp with time zone NOT NULL DEFAULT (now()),
    updated_at timestamp with time zone NOT NULL DEFAULT (now()),
    version bigint NOT NULL DEFAULT 1,
    CONSTRAINT "PK_shop_service_message" PRIMARY KEY (id),
    CONSTRAINT "AK_shop_service_message_tenant_id_id" UNIQUE (tenant_id, id)
);



CREATE TABLE IF NOT EXISTS shop_service_staff (
    id uuid NOT NULL,
    user_id uuid,
    nickname character varying(64) NOT NULL,
    avatar character varying(512) NOT NULL,
    online boolean NOT NULL,
    status boolean NOT NULL,
    tenant_id uuid NOT NULL,
    created_at timestamp with time zone NOT NULL DEFAULT (now()),
    updated_at timestamp with time zone NOT NULL DEFAULT (now()),
    version bigint NOT NULL DEFAULT 1,
    CONSTRAINT "PK_shop_service_staff" PRIMARY KEY (id),
    CONSTRAINT "AK_shop_service_staff_tenant_id_id" UNIQUE (tenant_id, id)
);



CREATE TABLE IF NOT EXISTS shop_shipping_templates (
    id uuid NOT NULL,
    name character varying(128) NOT NULL,
    type integer NOT NULL,
    appoint boolean NOT NULL,
    sort integer NOT NULL,
    tenant_id uuid NOT NULL,
    created_at timestamp with time zone NOT NULL DEFAULT (now()),
    updated_at timestamp with time zone NOT NULL DEFAULT (now()),
    version bigint NOT NULL DEFAULT 1,
    CONSTRAINT "PK_shop_shipping_templates" PRIMARY KEY (id),
    CONSTRAINT "AK_shop_shipping_templates_tenant_id_id" UNIQUE (tenant_id, id)
);



CREATE TABLE IF NOT EXISTS shop_shipping_templates_free (
    id uuid NOT NULL,
    temp_id uuid NOT NULL,
    city_id integer NOT NULL,
    number integer NOT NULL,
    price numeric(18,2) NOT NULL,
    type integer NOT NULL,
    title character varying(256) NOT NULL,
    tenant_id uuid NOT NULL,
    created_at timestamp with time zone NOT NULL DEFAULT (now()),
    updated_at timestamp with time zone NOT NULL DEFAULT (now()),
    version bigint NOT NULL DEFAULT 1,
    CONSTRAINT "PK_shop_shipping_templates_free" PRIMARY KEY (id),
    CONSTRAINT "AK_shop_shipping_templates_free_tenant_id_id" UNIQUE (tenant_id, id)
);



CREATE TABLE IF NOT EXISTS shop_shipping_templates_region (
    id uuid NOT NULL,
    temp_id uuid NOT NULL,
    city_id integer NOT NULL,
    first numeric(18,2) NOT NULL,
    first_price numeric(18,2) NOT NULL,
    renewal numeric(18,2) NOT NULL,
    renewal_price numeric(18,2) NOT NULL,
    type integer NOT NULL,
    title character varying(256) NOT NULL,
    tenant_id uuid NOT NULL,
    created_at timestamp with time zone NOT NULL DEFAULT (now()),
    updated_at timestamp with time zone NOT NULL DEFAULT (now()),
    version bigint NOT NULL DEFAULT 1,
    CONSTRAINT "PK_shop_shipping_templates_region" PRIMARY KEY (id),
    CONSTRAINT "AK_shop_shipping_templates_region_tenant_id_id" UNIQUE (tenant_id, id)
);



CREATE TABLE IF NOT EXISTS shop_sms_record (
    id uuid NOT NULL,
    phone character varying(32) NOT NULL,
    content character varying(512) NOT NULL,
    template_id character varying(64) NOT NULL,
    result_code integer NOT NULL,
    memo character varying(256) NOT NULL,
    tenant_id uuid NOT NULL,
    created_at timestamp with time zone NOT NULL DEFAULT (now()),
    updated_at timestamp with time zone NOT NULL DEFAULT (now()),
    version bigint NOT NULL DEFAULT 1,
    CONSTRAINT "PK_shop_sms_record" PRIMARY KEY (id),
    CONSTRAINT "AK_shop_sms_record_tenant_id_id" UNIQUE (tenant_id, id)
);



CREATE TABLE IF NOT EXISTS shop_system_attachment (
    id uuid NOT NULL,
    name character varying(128) NOT NULL,
    att_dir character varying(512) NOT NULL,
    satt_dir character varying(512) NOT NULL,
    att_size bigint NOT NULL,
    att_type character varying(64) NOT NULL,
    pid uuid,
    image_type integer NOT NULL,
    tenant_id uuid NOT NULL,
    created_at timestamp with time zone NOT NULL DEFAULT (now()),
    updated_at timestamp with time zone NOT NULL DEFAULT (now()),
    version bigint NOT NULL DEFAULT 1,
    CONSTRAINT "PK_shop_system_attachment" PRIMARY KEY (id),
    CONSTRAINT "AK_shop_system_attachment_tenant_id_id" UNIQUE (tenant_id, id)
);



CREATE TABLE IF NOT EXISTS shop_system_city (
    id uuid NOT NULL,
    city_id integer NOT NULL,
    parent_id integer NOT NULL,
    level integer NOT NULL,
    name character varying(64) NOT NULL,
    area_code character varying(32) NOT NULL,
    is_show boolean NOT NULL,
    tenant_id uuid NOT NULL,
    created_at timestamp with time zone NOT NULL DEFAULT (now()),
    updated_at timestamp with time zone NOT NULL DEFAULT (now()),
    version bigint NOT NULL DEFAULT 1,
    CONSTRAINT "PK_shop_system_city" PRIMARY KEY (id),
    CONSTRAINT "AK_shop_system_city_tenant_id_id" UNIQUE (tenant_id, id)
);



CREATE TABLE IF NOT EXISTS shop_system_config (
    id uuid NOT NULL,
    name character varying(128) NOT NULL,
    title character varying(128) NOT NULL,
    form_id uuid,
    value character varying(2048) NOT NULL,
    status boolean NOT NULL,
    tenant_id uuid NOT NULL,
    created_at timestamp with time zone NOT NULL DEFAULT (now()),
    updated_at timestamp with time zone NOT NULL DEFAULT (now()),
    version bigint NOT NULL DEFAULT 1,
    CONSTRAINT "PK_shop_system_config" PRIMARY KEY (id),
    CONSTRAINT "AK_shop_system_config_tenant_id_id" UNIQUE (tenant_id, id)
);



CREATE TABLE IF NOT EXISTS shop_system_form_temp (
    id uuid NOT NULL,
    name character varying(128) NOT NULL,
    info character varying(256) NOT NULL,
    content text NOT NULL,
    tenant_id uuid NOT NULL,
    created_at timestamp with time zone NOT NULL DEFAULT (now()),
    updated_at timestamp with time zone NOT NULL DEFAULT (now()),
    version bigint NOT NULL DEFAULT 1,
    CONSTRAINT "PK_shop_system_form_temp" PRIMARY KEY (id),
    CONSTRAINT "AK_shop_system_form_temp_tenant_id_id" UNIQUE (tenant_id, id)
);



CREATE TABLE IF NOT EXISTS shop_system_group (
    id uuid NOT NULL,
    name character varying(128) NOT NULL,
    info character varying(256) NOT NULL,
    form_id uuid,
    tenant_id uuid NOT NULL,
    created_at timestamp with time zone NOT NULL DEFAULT (now()),
    updated_at timestamp with time zone NOT NULL DEFAULT (now()),
    version bigint NOT NULL DEFAULT 1,
    CONSTRAINT "PK_shop_system_group" PRIMARY KEY (id),
    CONSTRAINT "AK_shop_system_group_tenant_id_id" UNIQUE (tenant_id, id)
);



CREATE TABLE IF NOT EXISTS shop_system_group_data (
    id uuid NOT NULL,
    gid uuid NOT NULL,
    value text NOT NULL,
    sort integer NOT NULL,
    status boolean NOT NULL,
    tenant_id uuid NOT NULL,
    created_at timestamp with time zone NOT NULL DEFAULT (now()),
    updated_at timestamp with time zone NOT NULL DEFAULT (now()),
    version bigint NOT NULL DEFAULT 1,
    CONSTRAINT "PK_shop_system_group_data" PRIMARY KEY (id),
    CONSTRAINT "AK_shop_system_group_data_tenant_id_id" UNIQUE (tenant_id, id)
);



CREATE TABLE IF NOT EXISTS shop_system_notification (
    id uuid NOT NULL,
    mark character varying(64) NOT NULL,
    title character varying(128) NOT NULL,
    content character varying(1024) NOT NULL,
    type integer NOT NULL,
    status boolean NOT NULL,
    tenant_id uuid NOT NULL,
    created_at timestamp with time zone NOT NULL DEFAULT (now()),
    updated_at timestamp with time zone NOT NULL DEFAULT (now()),
    version bigint NOT NULL DEFAULT 1,
    CONSTRAINT "PK_shop_system_notification" PRIMARY KEY (id),
    CONSTRAINT "AK_shop_system_notification_tenant_id_id" UNIQUE (tenant_id, id)
);



CREATE TABLE IF NOT EXISTS shop_system_store (
    id uuid NOT NULL,
    name character varying(128) NOT NULL,
    introduction character varying(256) NOT NULL,
    phone character varying(32) NOT NULL,
    address character varying(256) NOT NULL,
    detailed_address character varying(256) NOT NULL,
    image character varying(512) NOT NULL,
    latitude character varying(32) NOT NULL,
    longitude character varying(32) NOT NULL,
    day_time character varying(64) NOT NULL,
    is_show boolean NOT NULL,
    is_del boolean NOT NULL,
    tenant_id uuid NOT NULL,
    created_at timestamp with time zone NOT NULL DEFAULT (now()),
    updated_at timestamp with time zone NOT NULL DEFAULT (now()),
    version bigint NOT NULL DEFAULT 1,
    CONSTRAINT "PK_shop_system_store" PRIMARY KEY (id),
    CONSTRAINT "AK_shop_system_store_tenant_id_id" UNIQUE (tenant_id, id)
);



CREATE TABLE IF NOT EXISTS shop_system_store_staff (
    id uuid NOT NULL,
    user_id uuid NOT NULL,
    store_id uuid NOT NULL,
    staff_name character varying(64) NOT NULL,
    phone character varying(32) NOT NULL,
    avatar character varying(512) NOT NULL,
    verify_status boolean NOT NULL,
    status boolean NOT NULL,
    tenant_id uuid NOT NULL,
    created_at timestamp with time zone NOT NULL DEFAULT (now()),
    updated_at timestamp with time zone NOT NULL DEFAULT (now()),
    version bigint NOT NULL DEFAULT 1,
    CONSTRAINT "PK_shop_system_store_staff" PRIMARY KEY (id),
    CONSTRAINT "AK_shop_system_store_staff_tenant_id_id" UNIQUE (tenant_id, id)
);



CREATE TABLE IF NOT EXISTS shop_system_user_level (
    id uuid NOT NULL,
    name character varying(128) NOT NULL,
    experience integer NOT NULL,
    is_show boolean NOT NULL,
    grade integer NOT NULL,
    discount integer NOT NULL,
    icon character varying(512) NOT NULL,
    is_del boolean NOT NULL,
    tenant_id uuid NOT NULL,
    created_at timestamp with time zone NOT NULL DEFAULT (now()),
    updated_at timestamp with time zone NOT NULL DEFAULT (now()),
    version bigint NOT NULL DEFAULT 1,
    CONSTRAINT "PK_shop_system_user_level" PRIMARY KEY (id),
    CONSTRAINT "AK_shop_system_user_level_tenant_id_id" UNIQUE (tenant_id, id)
);



CREATE TABLE IF NOT EXISTS shop_system_user_task (
    id uuid NOT NULL,
    level_id integer NOT NULL,
    name character varying(128) NOT NULL,
    task_type character varying(64) NOT NULL,
    number integer NOT NULL,
    experience integer NOT NULL,
    is_show boolean NOT NULL,
    is_must boolean NOT NULL,
    sort integer NOT NULL,
    illustrate character varying(256) NOT NULL,
    tenant_id uuid NOT NULL,
    created_at timestamp with time zone NOT NULL DEFAULT (now()),
    updated_at timestamp with time zone NOT NULL DEFAULT (now()),
    version bigint NOT NULL DEFAULT 1,
    CONSTRAINT "PK_shop_system_user_task" PRIMARY KEY (id),
    CONSTRAINT "AK_shop_system_user_task_tenant_id_id" UNIQUE (tenant_id, id)
);



CREATE TABLE IF NOT EXISTS shop_user (
    id uuid NOT NULL,
    account character varying(64) NOT NULL,
    password_hash character varying(256) NOT NULL,
    security_stamp uuid NOT NULL,
    real_name character varying(64) NOT NULL,
    birthday character varying(32) NOT NULL,
    card_id character varying(32) NOT NULL,
    mark character varying(255) NOT NULL,
    group_id character varying(255) NOT NULL,
    tag_id character varying(255) NOT NULL,
    nickname character varying(128) NOT NULL,
    avatar character varying(512) NOT NULL,
    phone character varying(32) NOT NULL,
    add_ip character varying(64) NOT NULL,
    last_ip character varying(64) NOT NULL,
    now_money numeric(18,2) NOT NULL,
    brokerage_price numeric(18,2) NOT NULL,
    integral integer NOT NULL,
    experience integer NOT NULL,
    sign_num integer NOT NULL,
    status integer NOT NULL,
    level integer NOT NULL,
    spread_uid uuid,
    spread_time timestamp with time zone,
    user_type character varying(32) NOT NULL,
    is_promoter boolean NOT NULL,
    pay_count integer NOT NULL,
    spread_count integer NOT NULL,
    addres character varying(255) NOT NULL,
    login_type character varying(32) NOT NULL,
    last_login_time timestamp with time zone,
    sex integer NOT NULL,
    country character varying(32) NOT NULL,
    is_logoff boolean NOT NULL,
    tenant_id uuid NOT NULL,
    created_at timestamp with time zone NOT NULL DEFAULT (now()),
    updated_at timestamp with time zone NOT NULL DEFAULT (now()),
    version bigint NOT NULL DEFAULT 1,
    CONSTRAINT "PK_shop_user" PRIMARY KEY (id),
    CONSTRAINT "AK_shop_user_tenant_id_id" UNIQUE (tenant_id, id)
);



CREATE TABLE IF NOT EXISTS shop_user_address (
    id uuid NOT NULL,
    user_id uuid NOT NULL,
    real_name character varying(64) NOT NULL,
    phone character varying(32) NOT NULL,
    province character varying(64) NOT NULL,
    city character varying(64) NOT NULL,
    city_id integer NOT NULL,
    district character varying(64) NOT NULL,
    detail character varying(256) NOT NULL,
    post_code integer NOT NULL,
    longitude character varying(32) NOT NULL,
    latitude character varying(32) NOT NULL,
    is_default boolean NOT NULL,
    is_del boolean NOT NULL,
    tenant_id uuid NOT NULL,
    created_at timestamp with time zone NOT NULL DEFAULT (now()),
    updated_at timestamp with time zone NOT NULL DEFAULT (now()),
    version bigint NOT NULL DEFAULT 1,
    CONSTRAINT "PK_shop_user_address" PRIMARY KEY (id),
    CONSTRAINT "AK_shop_user_address_tenant_id_id" UNIQUE (tenant_id, id)
);



CREATE TABLE IF NOT EXISTS shop_user_bill (
    id uuid NOT NULL,
    user_id uuid NOT NULL,
    link_id character varying(64) NOT NULL,
    pm integer NOT NULL,
    title character varying(128) NOT NULL,
    category character varying(64) NOT NULL,
    type character varying(64) NOT NULL,
    number numeric(18,2) NOT NULL,
    balance numeric(18,2) NOT NULL,
    mark character varying(255) NOT NULL,
    status integer NOT NULL,
    tenant_id uuid NOT NULL,
    created_at timestamp with time zone NOT NULL DEFAULT (now()),
    updated_at timestamp with time zone NOT NULL DEFAULT (now()),
    version bigint NOT NULL DEFAULT 1,
    CONSTRAINT "PK_shop_user_bill" PRIMARY KEY (id),
    CONSTRAINT "AK_shop_user_bill_tenant_id_id" UNIQUE (tenant_id, id)
);



CREATE TABLE IF NOT EXISTS shop_user_brokerage_record (
    id uuid NOT NULL,
    user_id uuid NOT NULL,
    link_id character varying(64) NOT NULL,
    link_type character varying(32) NOT NULL,
    type integer NOT NULL,
    title character varying(128) NOT NULL,
    price numeric(18,2) NOT NULL,
    balance numeric(18,2) NOT NULL,
    mark character varying(255) NOT NULL,
    status integer NOT NULL,
    tenant_id uuid NOT NULL,
    created_at timestamp with time zone NOT NULL DEFAULT (now()),
    updated_at timestamp with time zone NOT NULL DEFAULT (now()),
    version bigint NOT NULL DEFAULT 1,
    CONSTRAINT "PK_shop_user_brokerage_record" PRIMARY KEY (id),
    CONSTRAINT "AK_shop_user_brokerage_record_tenant_id_id" UNIQUE (tenant_id, id)
);



CREATE TABLE IF NOT EXISTS shop_user_experience_record (
    id uuid NOT NULL,
    user_id uuid NOT NULL,
    link_id character varying(64) NOT NULL,
    link_type character varying(32) NOT NULL,
    type integer NOT NULL,
    title character varying(128) NOT NULL,
    experience integer NOT NULL,
    balance integer NOT NULL,
    mark character varying(255) NOT NULL,
    status integer NOT NULL,
    tenant_id uuid NOT NULL,
    created_at timestamp with time zone NOT NULL DEFAULT (now()),
    updated_at timestamp with time zone NOT NULL DEFAULT (now()),
    version bigint NOT NULL DEFAULT 1,
    CONSTRAINT "PK_shop_user_experience_record" PRIMARY KEY (id),
    CONSTRAINT "AK_shop_user_experience_record_tenant_id_id" UNIQUE (tenant_id, id)
);



CREATE TABLE IF NOT EXISTS shop_user_extract (
    id uuid NOT NULL,
    user_id uuid NOT NULL,
    real_name character varying(64) NOT NULL,
    extract_type character varying(32) NOT NULL,
    bank_code character varying(64) NOT NULL,
    bank_name character varying(128) NOT NULL,
    alipay_code character varying(64) NOT NULL,
    wechat character varying(64) NOT NULL,
    extract_price numeric(18,2) NOT NULL,
    mark character varying(255) NOT NULL,
    balance numeric(18,2) NOT NULL,
    status integer NOT NULL,
    tenant_id uuid NOT NULL,
    created_at timestamp with time zone NOT NULL DEFAULT (now()),
    updated_at timestamp with time zone NOT NULL DEFAULT (now()),
    version bigint NOT NULL DEFAULT 1,
    CONSTRAINT "PK_shop_user_extract" PRIMARY KEY (id),
    CONSTRAINT "AK_shop_user_extract_tenant_id_id" UNIQUE (tenant_id, id)
);



CREATE TABLE IF NOT EXISTS shop_user_group (
    id uuid NOT NULL,
    group_name character varying(64) NOT NULL,
    tenant_id uuid NOT NULL,
    created_at timestamp with time zone NOT NULL DEFAULT (now()),
    updated_at timestamp with time zone NOT NULL DEFAULT (now()),
    version bigint NOT NULL DEFAULT 1,
    CONSTRAINT "PK_shop_user_group" PRIMARY KEY (id),
    CONSTRAINT "AK_shop_user_group_tenant_id_id" UNIQUE (tenant_id, id)
);



CREATE TABLE IF NOT EXISTS shop_user_integral_record (
    id uuid NOT NULL,
    user_id uuid NOT NULL,
    link_id character varying(64) NOT NULL,
    link_type character varying(32) NOT NULL,
    type integer NOT NULL,
    title character varying(128) NOT NULL,
    integral integer NOT NULL,
    balance integer NOT NULL,
    mark character varying(255) NOT NULL,
    status integer NOT NULL,
    tenant_id uuid NOT NULL,
    created_at timestamp with time zone NOT NULL DEFAULT (now()),
    updated_at timestamp with time zone NOT NULL DEFAULT (now()),
    version bigint NOT NULL DEFAULT 1,
    CONSTRAINT "PK_shop_user_integral_record" PRIMARY KEY (id),
    CONSTRAINT "AK_shop_user_integral_record_tenant_id_id" UNIQUE (tenant_id, id)
);



CREATE TABLE IF NOT EXISTS shop_user_recharge (
    id uuid NOT NULL,
    user_id uuid NOT NULL,
    order_id character varying(64) NOT NULL,
    price numeric(18,2) NOT NULL,
    give_price numeric(18,2) NOT NULL,
    recharge_type character varying(32) NOT NULL,
    paid boolean NOT NULL,
    pay_time timestamp with time zone,
    tenant_id uuid NOT NULL,
    created_at timestamp with time zone NOT NULL DEFAULT (now()),
    updated_at timestamp with time zone NOT NULL DEFAULT (now()),
    version bigint NOT NULL DEFAULT 1,
    CONSTRAINT "PK_shop_user_recharge" PRIMARY KEY (id),
    CONSTRAINT "AK_shop_user_recharge_tenant_id_id" UNIQUE (tenant_id, id)
);



CREATE TABLE IF NOT EXISTS shop_user_sign (
    id uuid NOT NULL,
    user_id uuid NOT NULL,
    title character varying(128) NOT NULL,
    number integer NOT NULL,
    balance integer NOT NULL,
    sign_date date NOT NULL,
    tenant_id uuid NOT NULL,
    created_at timestamp with time zone NOT NULL DEFAULT (now()),
    updated_at timestamp with time zone NOT NULL DEFAULT (now()),
    version bigint NOT NULL DEFAULT 1,
    CONSTRAINT "PK_shop_user_sign" PRIMARY KEY (id),
    CONSTRAINT "AK_shop_user_sign_tenant_id_id" UNIQUE (tenant_id, id)
);



CREATE TABLE IF NOT EXISTS shop_user_tag (
    id uuid NOT NULL,
    name character varying(64) NOT NULL,
    tenant_id uuid NOT NULL,
    created_at timestamp with time zone NOT NULL DEFAULT (now()),
    updated_at timestamp with time zone NOT NULL DEFAULT (now()),
    version bigint NOT NULL DEFAULT 1,
    CONSTRAINT "PK_shop_user_tag" PRIMARY KEY (id),
    CONSTRAINT "AK_shop_user_tag_tenant_id_id" UNIQUE (tenant_id, id)
);



CREATE TABLE IF NOT EXISTS shop_wechat_record (
    id uuid NOT NULL,
    category character varying(64) NOT NULL,
    key_name character varying(128) NOT NULL,
    title character varying(128) NOT NULL,
    content text NOT NULL,
    status boolean NOT NULL,
    tenant_id uuid NOT NULL,
    created_at timestamp with time zone NOT NULL DEFAULT (now()),
    updated_at timestamp with time zone NOT NULL DEFAULT (now()),
    version bigint NOT NULL DEFAULT 1,
    CONSTRAINT "PK_shop_wechat_record" PRIMARY KEY (id),
    CONSTRAINT "AK_shop_wechat_record_tenant_id_id" UNIQUE (tenant_id, id)
);



CREATE INDEX IF NOT EXISTS "IX_shop_article_tenant_id_category_id_status" ON shop_article (tenant_id, category_id, status);



CREATE INDEX IF NOT EXISTS "IX_shop_article_category_tenant_id_status_sort" ON shop_article_category (tenant_id, status, sort);



CREATE INDEX IF NOT EXISTS "IX_shop_cart_tenant_id_user_id_is_new_status" ON shop_cart (tenant_id, user_id, is_new, status);



CREATE INDEX IF NOT EXISTS "IX_shop_category_tenant_id_type_status_sort" ON shop_category (tenant_id, type, status, sort);



CREATE INDEX IF NOT EXISTS "IX_shop_coupon_tenant_id_status_is_del" ON shop_coupon (tenant_id, status, is_del);



CREATE INDEX IF NOT EXISTS "IX_shop_coupon_user_tenant_id_user_id_status" ON shop_coupon_user (tenant_id, user_id, status);



CREATE INDEX IF NOT EXISTS "IX_shop_express_tenant_id_code" ON shop_express (tenant_id, code);



CREATE UNIQUE INDEX IF NOT EXISTS "IX_shop_order_tenant_id_order_no" ON shop_order (tenant_id, order_no);



CREATE INDEX IF NOT EXISTS "IX_shop_order_tenant_id_user_id_is_del_status" ON shop_order (tenant_id, user_id, is_del, status);



CREATE INDEX IF NOT EXISTS "IX_shop_order_info_tenant_id_order_id" ON shop_order_info (tenant_id, order_id);



CREATE INDEX IF NOT EXISTS "IX_shop_order_status_tenant_id_order_id" ON shop_order_status (tenant_id, order_id);



CREATE INDEX IF NOT EXISTS "IX_shop_product_tenant_id_is_show_is_del_category_id" ON shop_product (tenant_id, is_show, is_del, category_id);



CREATE INDEX IF NOT EXISTS "IX_shop_product_attr_tenant_id_product_id" ON shop_product_attr (tenant_id, product_id);



CREATE INDEX IF NOT EXISTS "IX_shop_product_attr_value_tenant_id_product_id_unique_key" ON shop_product_attr_value (tenant_id, product_id, unique_key);



CREATE UNIQUE INDEX IF NOT EXISTS "IX_shop_product_relation_tenant_id_user_id_product_id_type_cat~" ON shop_product_relation (tenant_id, user_id, product_id, type, category);



CREATE INDEX IF NOT EXISTS "IX_shop_product_reply_tenant_id_product_id_is_del_created_at" ON shop_product_reply (tenant_id, product_id, is_del, created_at);



CREATE INDEX IF NOT EXISTS "IX_shop_product_rule_tenant_id_rule_name" ON shop_product_rule (tenant_id, rule_name);



CREATE INDEX IF NOT EXISTS "IX_shop_service_message_tenant_id_from_uid_to_uid_created_at" ON shop_service_message (tenant_id, from_uid, to_uid, created_at);



CREATE INDEX IF NOT EXISTS "IX_shop_service_staff_tenant_id_status" ON shop_service_staff (tenant_id, status);



CREATE INDEX IF NOT EXISTS "IX_shop_shipping_templates_tenant_id_sort" ON shop_shipping_templates (tenant_id, sort);



CREATE INDEX IF NOT EXISTS "IX_shop_shipping_templates_free_tenant_id_temp_id" ON shop_shipping_templates_free (tenant_id, temp_id);



CREATE INDEX IF NOT EXISTS "IX_shop_shipping_templates_region_tenant_id_temp_id" ON shop_shipping_templates_region (tenant_id, temp_id);



CREATE INDEX IF NOT EXISTS "IX_shop_sms_record_tenant_id_created_at" ON shop_sms_record (tenant_id, created_at);



CREATE INDEX IF NOT EXISTS "IX_shop_system_attachment_tenant_id_pid" ON shop_system_attachment (tenant_id, pid);



CREATE INDEX IF NOT EXISTS "IX_shop_system_city_tenant_id_parent_id_city_id" ON shop_system_city (tenant_id, parent_id, city_id);



CREATE UNIQUE INDEX IF NOT EXISTS "IX_shop_system_config_tenant_id_name" ON shop_system_config (tenant_id, name);



CREATE INDEX IF NOT EXISTS "IX_shop_system_form_temp_tenant_id_name" ON shop_system_form_temp (tenant_id, name);



CREATE INDEX IF NOT EXISTS "IX_shop_system_group_tenant_id_name" ON shop_system_group (tenant_id, name);



CREATE INDEX IF NOT EXISTS "IX_shop_system_group_data_tenant_id_gid" ON shop_system_group_data (tenant_id, gid);



CREATE INDEX IF NOT EXISTS "IX_shop_system_notification_tenant_id_mark" ON shop_system_notification (tenant_id, mark);



CREATE INDEX IF NOT EXISTS "IX_shop_system_store_tenant_id_is_show_is_del" ON shop_system_store (tenant_id, is_show, is_del);



CREATE INDEX IF NOT EXISTS "IX_shop_system_store_staff_tenant_id_store_id" ON shop_system_store_staff (tenant_id, store_id);



CREATE INDEX IF NOT EXISTS "IX_shop_system_user_level_tenant_id_grade" ON shop_system_user_level (tenant_id, grade);



CREATE INDEX IF NOT EXISTS "IX_shop_system_user_task_tenant_id_level_id" ON shop_system_user_task (tenant_id, level_id);



CREATE UNIQUE INDEX IF NOT EXISTS "IX_shop_user_tenant_id_account" ON shop_user (tenant_id, account);



CREATE INDEX IF NOT EXISTS "IX_shop_user_tenant_id_phone" ON shop_user (tenant_id, phone);



CREATE INDEX IF NOT EXISTS "IX_shop_user_address_tenant_id_user_id_is_del" ON shop_user_address (tenant_id, user_id, is_del);



CREATE INDEX IF NOT EXISTS "IX_shop_user_bill_tenant_id_user_id_category_created_at" ON shop_user_bill (tenant_id, user_id, category, created_at);



CREATE INDEX IF NOT EXISTS "IX_shop_user_brokerage_record_tenant_id_user_id_created_at" ON shop_user_brokerage_record (tenant_id, user_id, created_at);



CREATE INDEX IF NOT EXISTS "IX_shop_user_experience_record_tenant_id_user_id_created_at" ON shop_user_experience_record (tenant_id, user_id, created_at);



CREATE INDEX IF NOT EXISTS "IX_shop_user_extract_tenant_id_user_id_created_at" ON shop_user_extract (tenant_id, user_id, created_at);



CREATE INDEX IF NOT EXISTS "IX_shop_user_group_tenant_id_group_name" ON shop_user_group (tenant_id, group_name);



CREATE INDEX IF NOT EXISTS "IX_shop_user_integral_record_tenant_id_user_id_created_at" ON shop_user_integral_record (tenant_id, user_id, created_at);



CREATE UNIQUE INDEX IF NOT EXISTS "IX_shop_user_recharge_tenant_id_order_id" ON shop_user_recharge (tenant_id, order_id);



CREATE INDEX IF NOT EXISTS "IX_shop_user_recharge_tenant_id_user_id_created_at" ON shop_user_recharge (tenant_id, user_id, created_at);



CREATE UNIQUE INDEX IF NOT EXISTS "IX_shop_user_sign_tenant_id_user_id_sign_date" ON shop_user_sign (tenant_id, user_id, sign_date);



CREATE INDEX IF NOT EXISTS "IX_shop_user_tag_tenant_id_name" ON shop_user_tag (tenant_id, name);



CREATE INDEX IF NOT EXISTS "IX_shop_wechat_record_tenant_id_category_key_name" ON shop_wechat_record (tenant_id, category, key_name);



ALTER TABLE shop_user ADD COLUMN IF NOT EXISTS group_id character varying(255) NOT NULL DEFAULT '';
ALTER TABLE shop_user ADD COLUMN IF NOT EXISTS tag_id character varying(255) NOT NULL DEFAULT '';
