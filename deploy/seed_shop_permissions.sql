DO $$
DECLARE
    t_rec RECORD;
    r_id UUID;
    d_ops UUID;
    d_crm UUID;
    d_sys UUID;
    d_cfg UUID;
    m_id UUID;
    p_id UUID;
    page_rec RECORD;
    btn_rec RECORD;
BEGIN
    FOR t_rec IN SELECT id FROM sys_tenant LOOP
        SELECT id INTO r_id FROM sys_role WHERE tenant_id = t_rec.id AND code = 'ADMIN' LIMIT 1;

        -- 1. 目录: 商城运营
        SELECT id INTO d_ops FROM sys_menu WHERE tenant_id = t_rec.id AND path = '/shop' AND type = 1 LIMIT 1;
        IF d_ops IS NULL THEN
            d_ops := gen_random_uuid();
            INSERT INTO sys_menu (id, tenant_id, name, type, path, sort, visible, status)
            VALUES (d_ops, t_rec.id, '商城运营', 1, '/shop', 10, true, true);
        END IF;

        -- 2. 目录: 会员与营销
        SELECT id INTO d_crm FROM sys_menu WHERE tenant_id = t_rec.id AND path = '/shop-crm' AND type = 1 LIMIT 1;
        IF d_crm IS NULL THEN
            d_crm := gen_random_uuid();
            INSERT INTO sys_menu (id, tenant_id, name, type, path, sort, visible, status)
            VALUES (d_crm, t_rec.id, '会员与营销', 1, '/shop-crm', 20, true, true);
        END IF;

        -- 3. 目录: 商城配置
        SELECT id INTO d_sys FROM sys_menu WHERE tenant_id = t_rec.id AND path = '/shop-sys' AND type = 1 LIMIT 1;
        IF d_sys IS NULL THEN
            d_sys := gen_random_uuid();
            INSERT INTO sys_menu (id, tenant_id, name, type, path, sort, visible, status)
            VALUES (d_sys, t_rec.id, '商城配置', 1, '/shop-sys', 30, true, true);
        END IF;

        -- 3.1 子目录: 商城设置 (挂在商城配置 d_sys 下)
        SELECT id INTO d_cfg FROM sys_menu WHERE tenant_id = t_rec.id AND path = '/shop/config' AND type = 1 LIMIT 1;
        IF d_cfg IS NULL THEN
            UPDATE sys_menu SET parent_id = d_sys WHERE tenant_id = t_rec.id AND parent_id IN (
                SELECT id FROM sys_menu WHERE tenant_id = t_rec.id AND path = '/shop/config' AND type = 2
            );
            DELETE FROM sys_role_menus WHERE tenant_id = t_rec.id AND menu_id IN (
                SELECT id FROM sys_menu WHERE tenant_id = t_rec.id AND path = '/shop/config' AND type = 2
            );
            DELETE FROM sys_menu WHERE tenant_id = t_rec.id AND path = '/shop/config' AND type = 2;
            d_cfg := gen_random_uuid();
            INSERT INTO sys_menu (id, tenant_id, parent_id, name, type, path, sort, visible, status)
            VALUES (d_cfg, t_rec.id, d_sys, '商城设置', 1, '/shop/config', 5, true, true);
        END IF;

        IF r_id IS NOT NULL THEN
            INSERT INTO sys_role_menus (tenant_id, role_id, menu_id) VALUES (t_rec.id, r_id, d_ops) ON CONFLICT DO NOTHING;
            INSERT INTO sys_role_menus (tenant_id, role_id, menu_id) VALUES (t_rec.id, r_id, d_crm) ON CONFLICT DO NOTHING;
            INSERT INTO sys_role_menus (tenant_id, role_id, menu_id) VALUES (t_rec.id, r_id, d_sys) ON CONFLICT DO NOTHING;
            INSERT INTO sys_role_menus (tenant_id, role_id, menu_id) VALUES (t_rec.id, r_id, d_cfg) ON CONFLICT DO NOTHING;
        END IF;

        -- 4. 页面菜单 (Type = 2)
        FOR page_rec IN
            SELECT * FROM (VALUES
                (d_ops, '商城概览', '/shop/dashboard', 'shop/dashboard/index', 'shop:statistics:query', 1),
                (d_ops, '商品管理', '/shop/product', 'shop/product/index', 'shop:product:query', 2),
                (d_ops, '商品分类', '/shop/category', 'shop/category/index', 'shop:category:query', 3),
                (d_ops, '规格模板', '/shop/rule', 'shop/rule/index', 'shop:product:rule', 4),
                (d_ops, '商品评论', '/shop/reply', 'shop/reply/index', 'shop:product:reply', 5),
                (d_ops, '订单管理', '/shop/order', 'shop/order/index', 'shop:order:query', 6),
                (d_crm, '会员列表', '/shop/member', 'shop/member/index', 'shop:member:query', 1),
                (d_crm, '分组/标签/等级', '/shop/member/meta', 'shop/member/group-tag', 'shop:member:query', 2),
                (d_crm, '优惠券管理', '/shop/coupon', 'shop/coupon/index', 'shop:coupon:query', 3),
                (d_crm, '秒杀管理', '/shop/seckill', 'shop/marketing/seckill', 'shop:coupon:query', 4),
                (d_crm, '拼团管理', '/shop/combination', 'shop/marketing/combination', 'shop:coupon:query', 5),
                (d_crm, '砍价管理', '/shop/bargain', 'shop/marketing/bargain', 'shop:coupon:query', 6),
                (d_crm, '财务与资金', '/shop/finance', 'shop/finance/index', 'shop:finance:query', 7),
                (d_crm, '分销管理', '/shop/retail', 'shop/retail/index', 'shop:retail:manage', 8),
                (d_sys, '文章管理', '/shop/article', 'shop/content/article', 'shop:content:manage', 1),
                (d_sys, '提货点与核销', '/shop/store', 'shop/content/store', 'shop:store:manage', 2),
                (d_sys, '物流与运费', '/shop/express', 'shop/content/express', 'shop:express:manage', 3),
                (d_sys, '素材附件', '/shop/attachment', 'shop/content/attachment', 'shop:attachment:manage', 4),
                (d_cfg, 'PC管理后台配置', '/shop/config/pc-admin', 'shop/platform/config', 'shop:platform:config', 1),
                (d_cfg, '商城基础与充值', '/shop/config/mall', 'shop/platform/config', 'shop:platform:config', 2),
                (d_cfg, '应用配置', '/shop/config/app', 'shop/platform/config', 'shop:platform:config', 3),
                (d_cfg, '支付配置', '/shop/config/pay', 'shop/platform/config', 'shop:platform:config', 4),
                (d_cfg, '文件上传配置', '/shop/config/upload', 'shop/platform/config', 'shop:platform:config', 5),
                (d_cfg, '第三方接口设置', '/shop/config/third-party', 'shop/platform/config', 'shop:platform:config', 6),
                (d_cfg, '高级键值配置', '/shop/config/raw-kv', 'shop/platform/config', 'shop:platform:config', 7),
                (d_sys, '组合数据', '/shop/group', 'shop/platform/group', 'shop:platform:config', 6),
                (d_sys, '通知模板', '/shop/notice', 'shop/platform/notice', 'shop:platform:config', 7),
                (d_sys, '微信与短信', '/shop/wechat-sms', 'shop/platform/wechat-sms', 'shop:platform:wechat', 8)
            ) AS v(parent_id, name, path, component, perm, sort)
        LOOP
            SELECT id INTO m_id FROM sys_menu WHERE tenant_id = t_rec.id AND path = page_rec.path AND type = 2 LIMIT 1;
            IF m_id IS NULL THEN
                m_id := gen_random_uuid();
                INSERT INTO sys_menu (id, tenant_id, parent_id, name, type, path, component, permission_code, sort, visible, status)
                VALUES (m_id, t_rec.id, page_rec.parent_id, page_rec.name, 2, page_rec.path, page_rec.component, page_rec.perm, page_rec.sort, true, true);
            ELSE
                UPDATE sys_menu
                SET parent_id = page_rec.parent_id, name = page_rec.name, component = page_rec.component, permission_code = page_rec.perm, sort = page_rec.sort
                WHERE id = m_id;
            END IF;
            IF r_id IS NOT NULL THEN
                INSERT INTO sys_role_menus (tenant_id, role_id, menu_id) VALUES (t_rec.id, r_id, m_id) ON CONFLICT DO NOTHING;
            END IF;
        END LOOP;

        -- 5. 按钮/接口权限 (Type = 3) — 归属到对应页面菜单下并赋予中文名称
        FOR btn_rec IN
            SELECT * FROM (VALUES
                ('/shop/dashboard', '统计查询', 'shop:statistics:query', 1),
                ('/shop/product', '商品查询', 'shop:product:query', 1),
                ('/shop/product', '商品管理', 'shop:product:manage', 2),
                ('/shop/category', '分类查询', 'shop:category:query', 1),
                ('/shop/category', '分类管理', 'shop:category:manage', 2),
                ('/shop/rule', '规格模板管理', 'shop:product:rule', 1),
                ('/shop/reply', '商品评论管理', 'shop:product:reply', 1),
                ('/shop/order', '订单查询', 'shop:order:query', 1),
                ('/shop/order', '订单管理', 'shop:order:manage', 2),
                ('/shop/member', '会员查询', 'shop:member:query', 1),
                ('/shop/member', '会员管理', 'shop:member:manage', 2),
                ('/shop/coupon', '优惠券查询', 'shop:coupon:query', 1),
                ('/shop/coupon', '优惠券管理', 'shop:coupon:manage', 2),
                ('/shop/finance', '财务查询', 'shop:finance:query', 1),
                ('/shop/finance', '财务审核', 'shop:finance:manage', 2),
                ('/shop/retail', '分销管理', 'shop:retail:manage', 1),
                ('/shop/article', '内容管理', 'shop:content:manage', 1),
                ('/shop/store', '提货点管理', 'shop:store:manage', 1),
                ('/shop/express', '物流运费管理', 'shop:express:manage', 1),
                ('/shop/attachment', '素材附件管理', 'shop:attachment:manage', 1),
                ('/shop/config/pc-admin', '系统配置管理', 'shop:platform:config', 1),
                ('/shop/config/pc-admin', '平台兼容管理', 'shop:platform:system', 2),
                ('/shop/group', '组合数据管理', 'shop:platform:config', 1),
                ('/shop/notice', '通知模板管理', 'shop:platform:config', 1),
                ('/shop/wechat-sms', '微信配置管理', 'shop:platform:wechat', 1),
                ('/shop/wechat-sms', '短信服务管理', 'shop:platform:sms', 2)
            ) AS b(page_path, btn_name, perm_code, sort)
        LOOP
            SELECT id INTO p_id FROM sys_menu WHERE tenant_id = t_rec.id AND path = btn_rec.page_path AND type = 2 LIMIT 1;
            SELECT id INTO m_id FROM sys_menu WHERE tenant_id = t_rec.id AND parent_id = p_id AND permission_code = btn_rec.perm_code AND type = 3 LIMIT 1;
            IF m_id IS NULL THEN
                m_id := gen_random_uuid();
                INSERT INTO sys_menu (id, tenant_id, parent_id, name, type, permission_code, sort, visible, status)
                VALUES (m_id, t_rec.id, p_id, btn_rec.btn_name, 3, btn_rec.perm_code, btn_rec.sort, true, true);
            ELSE
                UPDATE sys_menu
                SET parent_id = p_id, name = btn_rec.btn_name, sort = btn_rec.sort
                WHERE id = m_id;
            END IF;
            IF r_id IS NOT NULL THEN
                INSERT INTO sys_role_menus (tenant_id, role_id, menu_id)
                VALUES (t_rec.id, r_id, m_id)
                ON CONFLICT DO NOTHING;
            END IF;
        END LOOP;
    END LOOP;
END $$;
