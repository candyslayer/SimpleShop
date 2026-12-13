<template>
  <a-card :bordered="false">
    <a-spin :spinning="loading">
      <template v-if="currentRouteKey === 'raw_kv'">
        <div style="margin-bottom: 12px; display: flex; justify-content: space-between; align-items: center">
          <a-input-search v-model:value="kvKeyword" placeholder="搜索配置 Key 或 Value" style="width: 280px" allow-clear />
          <a-button type="primary" @click="openCfgModal(null)">新增配置</a-button>
        </div>
        <a-table :data-source="filteredConfigs" :columns="cfgCols" row-key="id" :pagination="{ pageSize: 20 }" size="small">
          <template #bodyCell="{ column, record }">
            <template v-if="column.key === 'action'">
              <a-button type="link" size="small" @click="openCfgModal(record)">编辑</a-button>
            </template>
          </template>
        </a-table>
      </template>

      <a-tabs v-else-if="currentGroup" v-model:activeKey="activeL2" @change="syncCurrentForm">
        <a-tab-pane v-for="sub in currentGroup.children" :key="sub.key" :tab="sub.label">
          <a-form :label-col="{ span: 6 }" :wrapper-col="{ span: 12 }" style="margin-top: 16px">
            <a-form-item
              v-for="field in sub.fields"
              :key="field.name"
              :label="field.label"
              :required="field.required"
              :extra="field.extra"
            >
              <a-input
                v-if="field.type === 'input'"
                v-model:value="formModel[field.name]"
                :placeholder="field.placeholder || `请输入${field.label}`"
                allow-clear
              />

              <a-input-password
                v-else-if="field.type === 'password'"
                v-model:value="formModel[field.name]"
                :placeholder="field.placeholder || `请输入${field.label}`"
              />

              <a-textarea
                v-else-if="field.type === 'textarea'"
                v-model:value="formModel[field.name]"
                :rows="field.rows || 4"
                :placeholder="field.placeholder || `请输入${field.label}`"
              />

              <a-input-number
                v-else-if="field.type === 'number'"
                v-model:value="formModel[field.name]"
                :min="field.min ?? 0"
                :max="field.max ?? 9999999"
                :precision="field.precision ?? 0"
                style="width: 220px"
              />

              <a-radio-group v-else-if="field.type === 'radio'" v-model:value="formModel[field.name]">
                <a-radio v-for="opt in field.options" :key="opt.value" :value="opt.value">{{ opt.label }}</a-radio>
              </a-radio-group>

              <a-checkbox-group v-else-if="field.type === 'checkbox'" v-model:value="formModel[field.name]">
                <a-checkbox v-for="opt in field.options" :key="opt.value" :value="opt.value">{{ opt.label }}</a-checkbox>
              </a-checkbox-group>

              <a-switch
                v-else-if="field.type === 'switch'"
                :checked="formModel[field.name] === (field.activeValue ?? 'open')"
                @change="(val) => (formModel[field.name] = val ? (field.activeValue ?? 'open') : (field.inactiveValue ?? 'close'))"
              />

              <div v-else-if="field.type === 'image'" class="upload-field">
                <a-space align="center" :size="12">
                  <a-upload :show-upload-list="false" accept="image/*" :custom-request="(opt) => handleUpload(opt, field.name, 'image')">
                    <a-tooltip :title="formModel[field.name] ? '重新上传' : '上传图片'">
                      <a-button :loading="uploadingKey === field.name" shape="circle">
                        <template #icon><UploadOutlined /></template>
                      </a-button>
                    </a-tooltip>
                  </a-upload>
                  <a-image
                    v-if="formModel[field.name]"
                    :src="formModel[field.name]"
                    :width="48"
                    :height="48"
                    style="object-fit: cover; border-radius: 4px; border: 1px solid #f0f0f0"
                  />
                  <span class="upload-path">{{ formModel[field.name] || '暂未上传图片' }}</span>
                  <a-tooltip v-if="formModel[field.name]" title="清除">
                    <a-button type="text" danger size="small" @click="formModel[field.name] = ''">
                      <template #icon><DeleteOutlined /></template>
                    </a-button>
                  </a-tooltip>
                </a-space>
              </div>

              <div v-else-if="field.type === 'file'" class="upload-field" style="width: 100%">
                <div style="display: flex; align-items: flex-start; gap: 10px;">
                  <a-upload :show-upload-list="false" :accept="field.accept || '.p12,.pem,.crt,.key'" :custom-request="(opt) => handleCertParse(opt, field.name)">
                    <a-tooltip title="上传并解析证书 (.p12 / .pem)">
                      <a-button :loading="uploadingKey === field.name" shape="circle">
                        <template #icon><UploadOutlined /></template>
                      </a-button>
                    </a-tooltip>
                  </a-upload>
                  <a-textarea
                    v-model:value="formModel[field.name]"
                    :rows="3"
                    allow-clear
                    placeholder="可直接粘贴证书内容 / Base64，或点击左侧按钮上传 .p12/.pem 自动解析"
                    style="flex: 1"
                  />
                </div>
              </div>
            </a-form-item>

            <a-form-item :wrapper-col="{ offset: 6, span: 12 }">
              <a-button type="primary" :loading="saving" @click="saveCurrentSubTab(sub)">保存配置</a-button>
            </a-form-item>
          </a-form>
        </a-tab-pane>
      </a-tabs>
    </a-spin>

    <a-modal v-model:open="cfgModal" :title="cfgIsEdit ? '编辑配置' : '新增配置'" :confirm-loading="saving" @ok="saveCfg">
      <a-form :model="cfgForm" :label-col="{ span: 6 }" :wrapper-col="{ span: 16 }">
        <a-form-item label="配置 Key" required>
          <a-input v-model:value="cfgForm.key" :disabled="cfgIsEdit" placeholder="如: site_name" />
        </a-form-item>
        <a-form-item label="配置 Value" required>
          <a-textarea v-model:value="cfgForm.value" :rows="4" placeholder="请输入配置值" />
        </a-form-item>
      </a-form>
    </a-modal>
  </a-card>
</template>

<script setup>
import { ref, reactive, computed, watch, onMounted } from 'vue'
import { useRoute } from 'vue-router'
import { message } from 'ant-design-vue'
import { UploadOutlined, DeleteOutlined } from '@ant-design/icons-vue'
import { getConfigInfo, saveConfigForm, saveConfigUniq } from '@/api/shop/platform'
import { uploadAdminImage } from '@/api/shop/content'

const configSchema = [
  {
    key: 'pc_admin',
    label: 'PC管理后台配置',
    children: [
      {
        key: 'site_config',
        label: '站点配置',
        fields: [
          { name: 'api_url', label: 'Api地址(支付回调)', type: 'input', required: true, placeholder: '如: https://api.example.com' },
          { name: 'site_logo_lefttop', label: '后台左上角Logo', type: 'image' },
          { name: 'site_logo_square', label: '后台缩回菜单Logo', type: 'image' },
          { name: 'site_logo_login', label: '后台登录页Logo', type: 'image' },
          { name: 'admin_login_bg_pic', label: '登录页背景图', type: 'image' }
        ]
      },
      {
        key: 'logistics_config',
        label: '物流配置',
        fields: [
          { name: 'store_free_postage_switch', label: '全场满额包邮开关', type: 'radio', defaultValue: '0', options: [{ label: '关闭', value: '0' }, { label: '开启', value: '1' }] },
          { name: 'store_free_postage', label: '全场满额包邮(元)', type: 'number', defaultValue: 99, min: 0 },
          { name: 'tengxun_map_key', label: '腾讯地图KEY', type: 'input' },
          { name: 'store_self_mention', label: '开启提货点自提', type: 'radio', defaultValue: '0', options: [{ label: '关闭', value: '0' }, { label: '开启', value: '1' }] }
        ]
      }
    ]
  },
  {
    key: 'mall_config',
    label: '商城配置',
    children: [
      {
        key: 'mall_base',
        label: '商城基础配置',
        fields: [
          { name: 'site_name', label: '网站名称', type: 'input', required: true },
          { name: 'site_url', label: '网站地址', type: 'input', required: true },
          { name: 'front_api_url', label: '移动商城Api', type: 'input', required: true },
          { name: 'seo_title', label: 'SEO标题', type: 'input' },
          { name: 'store_stock', label: '警戒库存', type: 'number', defaultValue: 10, min: 0 },
          { name: 'order_cancel_time', label: '普通订单未支付取消(小时)', type: 'number', defaultValue: 2, min: 0 },
          { name: 'order_activity_time', label: '活动订单未支付取消(小时)', type: 'number', defaultValue: 1, min: 0 },
          { name: 'auto_take_delivery_day', label: '订单自动收货天数', type: 'number', defaultValue: 14, min: 1, max: 30 },
          { name: 'news_slides_limit', label: '新闻幻灯片数量上限', type: 'number', defaultValue: 2, min: 1, max: 10 },
          { name: 'stor_reason', label: '退货理由(换行分隔)', type: 'textarea', rows: 4 },
          { name: 'mobile_top_logo', label: '移动端顶部Logo', type: 'image' },
          { name: 'mobile_login_logo', label: '移动端登录页Logo', type: 'image' }
        ]
      },
      {
        key: 'recharge_config',
        label: '充值配置',
        fields: [
          { name: 'store_user_min_recharge', label: '用户最低充值金额', type: 'number', defaultValue: 1, min: 1, precision: 2 },
          { name: 'recharge_switch', label: '小程序充值开关', type: 'radio', defaultValue: 'true', options: [{ label: '开启', value: 'true' }, { label: '关闭', value: 'false' }] },
          { name: 'recharge_attention', label: '充值注意事项', type: 'textarea', rows: 4 }
        ]
      },
      {
        key: 'icp_config',
        label: '备案设置',
        fields: [
          { name: 'copyright_icp_number', label: 'ICP备案号', type: 'input' },
          { name: 'copyright_icp_number_url', label: 'ICP备案链接', type: 'input' },
          { name: 'copyright_internet_record', label: '公安备案号/版权', type: 'input' },
          { name: 'copyright_internet_record_url', label: '公安备案链接', type: 'input' }
        ]
      }
    ]
  },
  {
    key: 'app_config',
    label: '应用配置',
    children: [
      {
        key: 'wechat_official',
        label: '公众号配置',
        fields: [
          { name: 'wechat_appid', label: 'AppId', type: 'input', required: true },
          { name: 'wechat_appsecret', label: 'AppSecret', type: 'password', required: true },
          { name: 'wechat_share_title', label: '微信分享标题', type: 'input' },
          { name: 'wechat_share_synopsis', label: '微信分享简介', type: 'textarea', rows: 3 },
          { name: 'wechat_share_img', label: '微信分享图片', type: 'image' },
          { name: 'wechat_qrcode', label: '公众号二维码', type: 'image' },
          { name: 'h5_avatar', label: 'H5默认头像', type: 'image' },
          { name: 'wechat_public_login_type', label: '公众号登录方式', type: 'radio', defaultValue: '1', options: [{ label: '微信授权', value: '1' }, { label: '验证码登录', value: '2' }] }
        ]
      },
      {
        key: 'routine_config',
        label: '小程序配置',
        fields: [
          { name: 'routine_appid', label: 'AppId', type: 'input', required: true },
          { name: 'routine_appsecret', label: 'AppSecret', type: 'password', required: true },
          { name: 'routine_name', label: '小程序名称', type: 'input' },
          { name: 'routine_phone_verification', label: '手机号授权验证', type: 'checkbox', defaultValue: ['1', '2'], options: [{ label: '微信小程序验证', value: '1' }, { label: '短信验证', value: '2' }] }
        ]
      },
      {
        key: 'kf_config',
        label: '客服配置',
        fields: [
          { name: 'yzf_h5_url', label: '客服H5链接', type: 'input' },
          { name: 'consumer_hotline', label: '客服电话', type: 'input' },
          { name: 'telephone_service_switch', label: '电话服务', type: 'switch', activeValue: 'open', inactiveValue: 'close', defaultValue: 'close' },
          { name: 'wx_chat_independent', label: '小程序单独使用', type: 'switch', activeValue: 'open', inactiveValue: 'close', defaultValue: 'open' }
        ]
      }
    ]
  },
  {
    key: 'pay_config',
    label: '支付配置',
    children: [
      {
        key: 'pay_wechat',
        label: '公众号支付配置',
        fields: [
          { name: 'pay_weixin_open', label: '微信支付', type: 'radio', defaultValue: '1', options: [{ label: '开启', value: '1' }, { label: '关闭', value: '0' }] },
          { name: 'pay_weixin_appid', label: 'AppId', type: 'input', required: true },
          { name: 'pay_weixin_appsecret', label: 'AppSecret', type: 'password', required: true },
          { name: 'pay_weixin_mchid', label: 'Mchid(商户号)', type: 'input', required: true },
          { name: 'pay_weixin_key', label: 'Key(API密钥)', type: 'password', required: true },
          { name: 'pay_routine_client_p12', label: '公众号商户证书(.p12)', type: 'file', accept: '.p12,.pem', extra: '可直接上传 apiclient_cert.p12 证书文件' },
          { name: 'pay_weixin_certificate_path', label: '商户证书绝对路径', type: 'input', placeholder: '如: /www/cert/apiclient_cert.p12' },
          { name: 'paydir', label: '支付授权目录', type: 'textarea', rows: 3 }
        ]
      },
      {
        key: 'pay_routine',
        label: '小程序支付配置',
        fields: [
          { name: 'pay_routine_appid', label: 'AppId', type: 'input', required: true },
          { name: 'pay_routine_appsecret', label: 'AppSecret', type: 'password', required: true },
          { name: 'pay_routine_mchid', label: 'Mchid(商户号)', type: 'input', required: true },
          { name: 'pay_routine_key', label: 'Key(API密钥)', type: 'password', required: true },
          { name: 'pay_mini_client_p12', label: '小程序商户证书(.p12)', type: 'file', accept: '.p12,.pem', extra: '可直接上传 apiclient_cert.p12 证书文件' },
          { name: 'pay_routine_certificate_path', label: '商户证书绝对路径', type: 'input', placeholder: '如: /www/cert/apiclient_cert.p12' }
        ]
      },
      {
        key: 'pay_app',
        label: 'APP支付配置',
        fields: [
          { name: 'pay_weixin_app_appid', label: 'AppId', type: 'input' },
          { name: 'pay_weixin_app_mchid', label: 'Mchid(商户号)', type: 'input' },
          { name: 'pay_weixin_app_key', label: 'Key(API密钥)', type: 'password' },
          { name: 'pay_mini_app_client_p12', label: 'APP商户证书(.p12)', type: 'file', accept: '.p12,.pem' },
          { name: 'pay_weixin_app_certificate_path', label: '商户证书绝对路径', type: 'input' }
        ]
      },
      {
        key: 'pay_other',
        label: '余额与支付宝',
        fields: [
          { name: 'yue_pay_status', label: '余额支付', type: 'radio', defaultValue: '1', options: [{ label: '开启', value: '1' }, { label: '关闭', value: '0' }] },
          { name: 'ali_pay_status', label: '支付宝支付', type: 'radio', defaultValue: '1', options: [{ label: '开启', value: '1' }, { label: '关闭', value: '0' }] }
        ]
      }
    ]
  },
  {
    key: 'upload_config',
    label: '文件上传配置',
    children: [
      {
        key: 'upload_base',
        label: '基础配置',
        fields: [
          { name: 'uploadType', label: '存储类型', type: 'radio', defaultValue: '1', options: [{ label: '本地存储', value: '1' }, { label: '七牛云', value: '2' }, { label: '阿里云OSS', value: '3' }, { label: '腾讯云COS', value: '4' }] },
          { name: 'localUploadUrl', label: '本地域名地址', type: 'input' },
          { name: 'image_ext_str', label: '图片允许后缀', type: 'input', defaultValue: 'jpg,jpeg,gif,png,bmp' },
          { name: 'image_max_size', label: '图片大小上限(MB)', type: 'number', defaultValue: 10, min: 1 },
          { name: 'file_ext_str', label: '文件允许后缀', type: 'input', defaultValue: 'zip,doc,docx,xls,xlsx,pdf,pem,p12' },
          { name: 'file_max_size', label: '文件大小上限(MB)', type: 'number', defaultValue: 20, min: 1 },
          { name: 'file_is_save', label: '本地保存副本', type: 'radio', defaultValue: '1', options: [{ label: '是', value: '1' }, { label: '否', value: '0' }] }
        ]
      },
      {
        key: 'upload_ali',
        label: '阿里云OSS',
        fields: [
          { name: 'alUploadUrl', label: '访问域名', type: 'input' },
          { name: 'alAccessKey', label: 'AccessKey', type: 'input' },
          { name: 'alSecretKey', label: 'SecretKey', type: 'password' },
          { name: 'alStorageName', label: 'Bucket名称', type: 'input' },
          { name: 'alStorageRegion', label: 'Region区域', type: 'input' }
        ]
      }
    ]
  },
  {
    key: 'third_party',
    label: '第三方接口设置',
    children: [
      {
        key: 'express_query',
        label: '物流查询',
        fields: [
          { name: 'logistics_type', label: '查询渠道', type: 'radio', defaultValue: '1', options: [{ label: '一号通', value: '1' }, { label: '阿里云市场', value: '2' }] },
          { name: 'system_express_app_code', label: 'AppCode', type: 'input' }
        ]
      },
      {
        key: 'yly_print',
        label: '小票打印(易联云)',
        fields: [
          { name: 'ylyprint_status', label: '打印开关', type: 'radio', defaultValue: '0', options: [{ label: '开启', value: '1' }, { label: '关闭', value: '0' }] },
          { name: 'ylyprint_auto_status', label: '自动打印', type: 'radio', defaultValue: '1', options: [{ label: '开启', value: '1' }, { label: '关闭', value: '0' }] },
          { name: 'ylyprint_app_id', label: '应用ID', type: 'input' },
          { name: 'ylyprint_app_secret', label: '应用Secret', type: 'password' },
          { name: 'ylyprint_app_machine_code', label: '终端号', type: 'input' },
          { name: 'ylyprint_app_machine_msign', label: '终端密钥', type: 'password' }
        ]
      },
      {
        key: 'copy_product',
        label: '采集商品配置',
        fields: [
          { name: 'system_product_copy_type', label: '采集类型', type: 'radio', defaultValue: '1', options: [{ label: '一号通', value: '1' }, { label: '99Api', value: '2' }] },
          { name: 'copy_product_apikey', label: 'ApiKey', type: 'input' }
        ]
      }
    ]
  }
]

const route = useRoute()
const routeGroupMap = {
  'pc-admin': 'pc_admin',
  mall: 'mall_config',
  app: 'app_config',
  pay: 'pay_config',
  upload: 'upload_config',
  'third-party': 'third_party',
  'raw-kv': 'raw_kv'
}

const currentRouteKey = computed(() => {
  const seg = route.path.split('/').filter(Boolean).pop()
  return routeGroupMap[seg] || 'pc_admin'
})

const currentGroup = computed(() => configSchema.find((g) => g.key === currentRouteKey.value) || configSchema[0])

const loading = ref(false)
const saving = ref(false)
const uploadingKey = ref('')
const activeL2 = ref(configSchema[0].children[0].key)
const rawConfigs = ref([])
const formModel = reactive({})

const kvKeyword = ref('')
const cfgModal = ref(false)
const cfgIsEdit = ref(false)
const cfgForm = reactive({ key: '', value: '' })

const cfgCols = [
  { title: '配置 Key', dataIndex: 'name', width: 260 },
  { title: '配置 Value', dataIndex: 'value', ellipsis: true },
  { title: '操作', key: 'action', width: 90 }
]

const filteredConfigs = computed(() => {
  const kw = kvKeyword.value.trim().toLowerCase()
  if (!kw) return rawConfigs.value
  return rawConfigs.value.filter(
    (c) => (c.name || '').toLowerCase().includes(kw) || (c.value || '').toLowerCase().includes(kw)
  )
})

function normalizeStoredValue(rawVal, field) {
  if (rawVal === undefined || rawVal === null || rawVal === '') {
    return field.defaultValue ?? (field.type === 'number' ? 0 : field.type === 'checkbox' ? [] : '')
  }
  const clean = String(rawVal).replace(/^'|'$/g, '')
  if (field.type === 'number') {
    const num = Number(clean)
    return Number.isNaN(num) ? (field.defaultValue ?? 0) : num
  }
  if (field.type === 'checkbox') {
    return clean ? clean.split(',').filter(Boolean) : []
  }
  return clean
}

function serializeValue(val, field) {
  if (val === undefined || val === null) return ''
  if (field.type === 'checkbox' && Array.isArray(val)) return val.join(',')
  return String(val)
}

function syncCurrentForm() {
  const map = new Map(rawConfigs.value.map((c) => [c.name, c.value]))
  for (const group of configSchema) {
    for (const sub of group.children) {
      for (const field of sub.fields) {
        formModel[field.name] = normalizeStoredValue(map.get(field.name), field)
      }
    }
  }
}

watch(
  currentRouteKey,
  () => {
    if (currentRouteKey.value !== 'raw_kv' && currentGroup.value?.children?.length > 0) {
      activeL2.value = currentGroup.value.children[0].key
    }
    syncCurrentForm()
  },
  { immediate: true }
)

async function loadData() {
  loading.value = true
  try {
    rawConfigs.value = (await getConfigInfo({})) || []
    syncCurrentForm()
  } finally {
    loading.value = false
  }
}

async function handleUpload({ file, onSuccess, onError }, fieldName) {
  uploadingKey.value = fieldName
  try {
    const fd = new FormData()
    fd.append('multipart', file)
    const res = await uploadAdminImage(fd)
    formModel[fieldName] = res?.url || ''
    message.success('上传成功')
    onSuccess?.(res)
  } catch (err) {
    onError?.(err)
  } finally {
    uploadingKey.value = ''
  }
}

function readFileAsText(file) {
  return new Promise((resolve, reject) => {
    const reader = new FileReader()
    reader.onload = () => resolve(String(reader.result || ''))
    reader.onerror = () => reject(reader.error || new Error('读取文件失败'))
    reader.readAsText(file, 'utf-8')
  })
}

function readFileAsBase64(file) {
  return new Promise((resolve, reject) => {
    const reader = new FileReader()
    reader.onload = () => {
      const bytes = new Uint8Array(reader.result)
      let binary = ''
      const chunkSize = 0x8000
      for (let i = 0; i < bytes.length; i += chunkSize) {
        binary += String.fromCharCode(...bytes.subarray(i, i + chunkSize))
      }
      resolve(btoa(binary))
    }
    reader.onerror = () => reject(reader.error || new Error('读取文件失败'))
    reader.readAsArrayBuffer(file)
  })
}

async function handleCertParse({ file, onSuccess, onError }, fieldName) {
  uploadingKey.value = fieldName
  try {
    const lowerName = (file.name || '').toLowerCase()
    const isTextCert = lowerName.endsWith('.pem') || lowerName.endsWith('.crt') || lowerName.endsWith('.key') || lowerName.endsWith('.txt')
    const parsed = isTextCert ? await readFileAsText(file) : await readFileAsBase64(file)
    formModel[fieldName] = parsed.trim()
    message.success(`已解析 ${file.name} 到输入框`)
    onSuccess?.(parsed)
  } catch (err) {
    message.error(err?.message || '证书解析失败')
    onError?.(err)
  } finally {
    uploadingKey.value = ''
  }
}

async function saveCurrentSubTab(sub) {
  saving.value = true
  try {
    const fields = {}
    for (const field of sub.fields) {
      fields[field.name] = serializeValue(formModel[field.name], field)
    }
    await saveConfigForm({ formId: null, fields })
    message.success(`${sub.label}已保存`)
    await loadData()
  } finally {
    saving.value = false
  }
}

function openCfgModal(record) {
  cfgIsEdit.value = !!record
  cfgForm.key = record?.name || ''
  cfgForm.value = record?.value || ''
  cfgModal.value = true
}

async function saveCfg() {
  if (!cfgForm.key?.trim()) return message.warning('请输入配置 Key')
  saving.value = true
  try {
    await saveConfigUniq(cfgForm.key.trim(), cfgForm.value ?? '')
    message.success('配置已保存')
    cfgModal.value = false
    await loadData()
  } finally {
    saving.value = false
  }
}

onMounted(loadData)
</script>

<style scoped>
.upload-field {
  display: flex;
  align-items: center;
}
.upload-icon-btn {
  width: 48px;
  height: 48px;
  display: inline-flex;
  align-items: center;
  justify-content: center;
}
.upload-path {
  color: #595959;
  font-size: 13px;
  word-break: break-all;
}
</style>
