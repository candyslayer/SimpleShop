export const shopMenus = [
  {
    id: 'shop-root-ops',
    name: '商城运营',
    type: 1,
    path: '/shop',
    icon: 'ShopOutlined',
    visible: true,
    status: true,
    sort: 10,
    children: [
      { id: 'shop-dashboard', name: '商城概览', type: 2, path: '/shop/dashboard', component: 'shop/dashboard/index', icon: 'LineChartOutlined', permissionCode: 'shop:statistics:query', visible: true, status: true },
      { id: 'shop-product', name: '商品管理', type: 2, path: '/shop/product', component: 'shop/product/index', icon: 'ShoppingOutlined', permissionCode: 'shop:product:query', visible: true, status: true },
      { id: 'shop-category', name: '商品分类', type: 2, path: '/shop/category', component: 'shop/category/index', icon: 'AppstoreOutlined', permissionCode: 'shop:category:query', visible: true, status: true },
      { id: 'shop-rule', name: '规格模板', type: 2, path: '/shop/rule', component: 'shop/rule/index', icon: 'TagsOutlined', permissionCode: 'shop:product:rule', visible: true, status: true },
      { id: 'shop-reply', name: '商品评论', type: 2, path: '/shop/reply', component: 'shop/reply/index', icon: 'CommentOutlined', permissionCode: 'shop:product:reply', visible: true, status: true },
      { id: 'shop-order', name: '订单管理', type: 2, path: '/shop/order', component: 'shop/order/index', icon: 'OrderedListOutlined', permissionCode: 'shop:order:query', visible: true, status: true }
    ]
  },
  {
    id: 'shop-root-crm',
    name: '会员与营销',
    type: 1,
    path: '/shop-crm',
    icon: 'TeamOutlined',
    visible: true,
    status: true,
    sort: 20,
    children: [
      { id: 'shop-member', name: '会员列表', type: 2, path: '/shop/member', component: 'shop/member/index', icon: 'UserOutlined', permissionCode: 'shop:member:query', visible: true, status: true },
      { id: 'shop-member-meta', name: '分组/标签/等级', type: 2, path: '/shop/member/meta', component: 'shop/member/group-tag', icon: 'IdcardOutlined', permissionCode: 'shop:member:query', visible: true, status: true },
      { id: 'shop-coupon', name: '优惠券管理', type: 2, path: '/shop/coupon', component: 'shop/coupon/index', icon: 'GiftOutlined', permissionCode: 'shop:coupon:query', visible: true, status: true },
      { id: 'shop-seckill', name: '秒杀管理', type: 2, path: '/shop/seckill', component: 'shop/marketing/seckill', icon: 'ThunderboltOutlined', permissionCode: 'shop:coupon:query', visible: true, status: true },
      { id: 'shop-combination', name: '拼团管理', type: 2, path: '/shop/combination', component: 'shop/marketing/combination', icon: 'TeamOutlined', permissionCode: 'shop:coupon:query', visible: true, status: true },
      { id: 'shop-bargain', name: '砍价管理', type: 2, path: '/shop/bargain', component: 'shop/marketing/bargain', icon: 'TagsOutlined', permissionCode: 'shop:coupon:query', visible: true, status: true },
      { id: 'shop-finance', name: '财务与资金', type: 2, path: '/shop/finance', component: 'shop/finance/index', icon: 'AccountBookOutlined', permissionCode: 'shop:finance:query', visible: true, status: true },
      { id: 'shop-retail', name: '分销管理', type: 2, path: '/shop/retail', component: 'shop/retail/index', icon: 'ShareAltOutlined', permissionCode: 'shop:retail:manage', visible: true, status: true }
    ]
  },
  {
    id: 'shop-root-sys',
    name: '商城配置',
    type: 1,
    path: '/shop-sys',
    icon: 'SettingOutlined',
    visible: true,
    status: true,
    sort: 30,
    children: [
      { id: 'shop-article', name: '文章管理', type: 2, path: '/shop/article', component: 'shop/content/article', icon: 'FileTextOutlined', permissionCode: 'shop:content:manage', visible: true, status: true },
      { id: 'shop-store', name: '提货点与核销', type: 2, path: '/shop/store', component: 'shop/content/store', icon: 'EnvironmentOutlined', permissionCode: 'shop:store:manage', visible: true, status: true },
      { id: 'shop-express', name: '物流与运费', type: 2, path: '/shop/express', component: 'shop/content/express', icon: 'CarOutlined', permissionCode: 'shop:express:manage', visible: true, status: true },
      { id: 'shop-attachment', name: '素材附件', type: 2, path: '/shop/attachment', component: 'shop/content/attachment', icon: 'PictureOutlined', permissionCode: 'shop:attachment:manage', visible: true, status: true },
      {
        id: 'shop-config',
        name: '商城设置',
        type: 1,
        path: '/shop/config',
        icon: 'ToolOutlined',
        visible: true,
        status: true,
        children: [
          { id: 'shop-config-pc', name: 'PC管理后台配置', type: 2, path: '/shop/config/pc-admin', component: 'shop/platform/config', icon: 'DesktopOutlined', permissionCode: 'shop:platform:config', visible: true, status: true },
          { id: 'shop-config-mall', name: '商城基础与充值', type: 2, path: '/shop/config/mall', component: 'shop/platform/config', icon: 'ShopOutlined', permissionCode: 'shop:platform:config', visible: true, status: true },
          { id: 'shop-config-app', name: '应用配置', type: 2, path: '/shop/config/app', component: 'shop/platform/config', icon: 'AppstoreOutlined', permissionCode: 'shop:platform:config', visible: true, status: true },
          { id: 'shop-config-pay', name: '支付配置', type: 2, path: '/shop/config/pay', component: 'shop/platform/config', icon: 'PayCircleOutlined', permissionCode: 'shop:platform:config', visible: true, status: true },
          { id: 'shop-config-upload', name: '文件上传配置', type: 2, path: '/shop/config/upload', component: 'shop/platform/config', icon: 'CloudUploadOutlined', permissionCode: 'shop:platform:config', visible: true, status: true },
          { id: 'shop-config-third', name: '第三方接口设置', type: 2, path: '/shop/config/third-party', component: 'shop/platform/config', icon: 'ApiOutlined', permissionCode: 'shop:platform:config', visible: true, status: true },
          { id: 'shop-config-kv', name: '高级键值配置', type: 2, path: '/shop/config/raw-kv', component: 'shop/platform/config', icon: 'CodeOutlined', permissionCode: 'shop:platform:config', visible: true, status: true }
        ]
      },
      { id: 'shop-group', name: '组合数据', type: 2, path: '/shop/group', component: 'shop/platform/group', icon: 'DatabaseOutlined', permissionCode: 'shop:platform:config', visible: true, status: true },
      { id: 'shop-notice', name: '通知模板', type: 2, path: '/shop/notice', component: 'shop/platform/notice', icon: 'BellOutlined', permissionCode: 'shop:platform:config', visible: true, status: true },
      { id: 'shop-wechat-sms', name: '微信与短信', type: 2, path: '/shop/wechat-sms', component: 'shop/platform/wechat-sms', icon: 'MessageOutlined', permissionCode: 'shop:platform:wechat', visible: true, status: true }
    ]
  }
]
