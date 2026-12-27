# v2rayN-preproxy

基于开源项目 [2dust/v2rayN](https://github.com/2dust/v2rayN) (`v7.21.3`, GPL-3.0) 的轻量定制版，专为**“机场前置 + 住宅/原生 IP 落地”链式代理**场景打造，解决高并发网页挤爆住宅 IP 并发上限、同时保证 Google / Gemini / AI 业务 **0 漏网**的痛点。

---

## 核心改动（仅改 8 个源码文件，50/50 单元测试通过）

### 1. 新增原生动态路由标签 `pre-proxy`（支持 Xray & sing-box，含 TUN）
在路由规则出站下拉框中新增 **`pre-proxy`** 虚拟出站标签，**自动跟随你在 `v2rayN` 中切换的任意节点**：
- **当前选中链式代理节点时**（订阅分组设置了 `落地代理 / NextProfile`，或 `ProxyChain`）：
  - 命中 `pre-proxy` 的流量自动解析为**当前链式代理的前置节点**（跳过后置住宅落地，释放住宅 IP 并发与带宽）；
  - 未命中的全部默认流量（Google / Gemini / AI / 社交 / 支付 / 未知域名）继续走 **`proxy`（后置住宅落地）**，**反向兜底保证 AI 域名绝不漏网**。
- **当前选中非链式单节点时**：
  - `pre-proxy` 自动无感回落为 `proxy`（直接走当前单节点，永不报错，自由切节点无需改规则）。
- **零 DNS 泄漏**：`V2rayDnsService` / `SingboxDnsService` 自动将 `pre-proxy` 域名纳入远程 DNS 解析。

### 2. 从代码层面关闭 `v2rayN` 自更新检查与升级推送
- 禁用 `UpdateService.CheckUpdateGuiN()` 与 `ECoreType.v2rayN` 的检查更新请求（零网络请求）；
- 更新窗口中 `v2rayN` 默认取消勾选且 `UpgradeN()` 置为空操作，避免意外覆盖定制二进制。

### 3. Linux `setcap` + Polkit 免密自动开启 TUN
- `CoreAdminManager.HasLinuxTunCapability()` 自动检测 `sing-box` 是否具备 `cap_net_admin`；
- 检测到能力后，`v2rayN` 启动与切换节点时**免 `sudo` 直接以普通用户启动 `sing-box` 开启 TUN**，不改 `sudoers`、不保存任何明文密码；
- 配合一键脚本写入最小权限 Polkit 策略，彻底消除 `systemd-resolved`（设定 DNS / 域 / 默认路由）的 3 次系统认证弹窗。

---

## 一键导入路由规则（提供 `pub` 与 `self` 两份）

两份规则均采用 **“最高优先级 `代理Google` → `pre-proxy` 非 AI 减压 → 国内直连 → 其余全部默认兜底走住宅 `proxy`”** 的防漏顺序：

| 规则文件 | 适用对象 | 说明 |
| :--- | :--- | :--- |
| [v2rayN_routing_preproxy_pub.json](custom/routing_rules/v2rayN_routing_preproxy_pub.json) | **通用公开版（推荐发给朋友/舍友）** | 109 个通用非 AI 减压域：开源包源（GitHub 静态域不含 Copilot、PyPI、NPM、Docker、Linux/ROS、学术论文库）+ 维基百科/主流媒体/网盘/Steam 静态下载 CDN |
| [v2rayN_routing_preproxy_self.json](custom/routing_rules/v2rayN_routing_preproxy_self.json) | **作者自用全量版** | 214 个自用非 AI 减压域（在 `pub` 基础上补充个人常用资源/媒体与面板域） |

**两份规则均严格保留在住宅 IP (`proxy`) 的流量**：
- 全部 Google / Gemini / YouTube / Antigravity / `*.run.app` / Firebase / `gcr.io` / `go.dev`
- 全部 AI / LLM 平台及中转站（OpenAI / ChatGPT / Claude / Anthropic / HuggingFace / DeepSeek / Kimi / Grok / GitHub Copilot 等）
- 全部海外社交与账号敏感站（X / Twitter / Reddit / Discord / Telegram / Steam 商店 / 支付 / Cloudflare / 代理商面板）及**一切未列出的未知域名**

### 导入步骤（`v2rayN` GUI）
1. 打开 `v2rayN` → **设置 → 路由设置** → 双击 `V4-绕过大陆(Whitelist)`（或新建规则集）；
2. 点击 **导入规则 → 从 URL 导入**（或下载 JSON 后 **从文件导入**）：
   - **通用版 (`pub`) Raw URL**：
     `https://raw.githubusercontent.com/nutdeer/v2rayN-preproxy/main/custom/routing_rules/v2rayN_routing_preproxy_pub.json`
   - **自用版 (`self`) Raw URL**：
     `https://raw.githubusercontent.com/nutdeer/v2rayN-preproxy/main/custom/routing_rules/v2rayN_routing_preproxy_self.json`
3. 弹窗询问“是否追加”时选择 **否（覆盖当前规则集）** → 确定保存并设为默认路由集即可生效。

---

## Linux x64 快速使用

### 方式一：直接下载预编译 Release（免安装 .NET SDK）
1. 从本仓库 [Releases](https://github.com/nutdeer/v2rayN-preproxy/releases) 下载 `v2rayN-linux-64-preproxy-v7.21.3.tar.gz`；
2. 备份并覆盖你原 `v2rayN-linux-64/` 目录中的 `v2rayN` 可执行文件（保留你原有的 `bin/`、`guiConfigs/` 不动）；
3. 如需 Linux 免输密码自动开启 TUN，执行一次一键配置脚本：
   ```bash
   sudo ./custom/scripts/setup-linux-tun-nopasswd.sh /你的路径/v2rayN-linux-64/bin/sing_box/sing-box
   ```
   *(注：仅在以后手动更新替换 `sing-box` 文件后需重跑一次该脚本。)*

### 方式二：从源码编译（需 .NET 8 SDK）
```bash
git clone --recursive https://github.com/nutdeer/v2rayN-preproxy.git
cd v2rayN-preproxy
chmod +x custom/scripts/build-linux-x64.sh
./custom/scripts/build-linux-x64.sh
```

---

## 目录说明

- `v2rayN/`：完整源码（基于 `2dust/v2rayN` `v7.21.3`）与新增单元测试 `v2rayN/ServiceLib.Tests/CoreConfig/PreProxyRoutingTests.cs`
- `custom/routing_rules/`：可直接导入 `v2rayN` 的 `pub` / `self` 路由规则 JSON
- `custom/scripts/`：Linux 免密 TUN 一键脚本与 Linux x64 编译脚本
- `custom/patches/`：独立的 `.patch` 补丁文件，方便审阅或移植到其他版本

## 致谢与许可

本项目基于 [2dust/v2rayN](https://github.com/2dust/v2rayN) 开发，遵循上游 **GPL-3.0** 开源协议。原仓库完整 README 保留为 [README.upstream.md](README.upstream.md)。
