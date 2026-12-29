# 练迹

离线健身日记，支持 **Android、iPhone / iPad、Mac 与 Windows**。第一次打开从空白日记开始，无需注册，可以直接记训练。

- **在线 / 苹果 / 电脑直接用（支持安装离线使用）**：[https://wangguo885.github.io/lianji/](https://wangguo885.github.io/lianji/)
- **Android / Windows 独立安装包下载**：[最新 Release 下载页](https://github.com/wangguo885/lianji/releases/latest)
- **功能建议与问题反馈**：[提交 GitHub Issue](https://github.com/wangguo885/lianji/issues)

<p>
  <img src="docs/welcome.png" width="30%" alt="首次选择训练计划">
  <img src="docs/home.png" width="30%" alt="上肢训练与当天进度">
  <img src="docs/food.png" width="30%" alt="饮食记录与估算明细">
</p>

截图使用虚构测试数据。热量数字只演示界面。

## 开始使用

| 平台 | 推荐方式 | 说明 |
| --- | --- | --- |
| **Android** | 从 [Releases](https://github.com/wangguo885/lianji/releases/latest) 下载 `Lianji-1.2.0.apk` | 需要 Android 8.0 或更高版本（推荐较新的 System WebView）。微信/QQ 转发易拦截 `.apk`，可使用同页的 `Lianji-1.2.0-Android.zip`。 |
| **iPhone / iPad（Apple）** | 用 Safari 打开 [在线地址](https://wangguo885.github.io/lianji/) → 点底部「分享」→「添加到主屏幕」 | 安装后可全屏独立打开并离线使用，已适配刘海/底部安全区与计时结束提示音。 |
| **Mac（Apple）** | macOS 14+ 用 Safari 打开 [在线地址](https://wangguo885.github.io/lianji/) → 菜单栏「文件 → 添加到程序坞」 | 也可通过 Chrome / Edge 地址栏安装为桌面应用，离线可用。 |
| **Windows** | 从 [Releases](https://github.com/wangguo885/lianji/releases/latest) 下载 `Lianji-1.2.0-Windows.zip` 解压运行 `Lianji.exe` | 纯离线独立窗口，无需安装依赖。首次运行如遇 SmartScreen 提示，可点「更多信息 → 仍要运行」；也可直接用 Edge / Chrome 打开在线地址一键「安装应用」，无安全拦截且自动更新。 |

各端及不同浏览器的数据彼此独立保存。首次打开可选择全身、上下肢、推拉腿或自由安排；点「开始记录」即可跳过身体资料，需要估算时随时在右上角「身体资料」补填。

**备份日记**：从右上角导出 JSON。换设备、卸载应用或清除浏览器数据前请先导出备份；恢复时可选择只加入缺少的日期或全部替换。应用会在本机记录上次导出日期，并在连续记录 7 天且超过 14 天未备份时在设置页温和提醒。只导入自己信任的本应用备份。

## 功能建议与问题反馈

点击右上角「反馈」，选择「功能建议」或「问题反馈」，填好标题和详情，点「预览反馈」。此时内容仍留在本机。两类草稿互相独立，只在本次运行期间保留。

<img src="docs/feedback.png" width="300" alt="问题反馈表单">

`v1.2.0` 已默认关联本仓库 `wangguo885/lianji`，点击「前往 GitHub 提交 ↗」即可跳转并自动带入标题、详情与应用版本。参数可能保存在浏览器历史中，登录后请核对内容再点击 GitHub 提交按钮。公开仓库的 Issue 对所有人可见，请勿填写联系方式、身体资料或其他隐私；应用不会自动附带日记、照片、备份或设备标识。

若无法访问 GitHub，可点击「复制内容」或通过系统分享菜单发送。提交完成后可在仓库的 [Issues](https://github.com/wangguo885/lianji/issues) 中查看回复。

## 每天可以做什么

| 页面 | 用法 |
| --- | --- |
| 首页 | 选训练日，记体重、腰围、步数、睡眠和饮水。除自由安排外，首次选定后按天轮换。 |
| 训练 | 选择或自定义动作，记录重量、次数和组数。计时训练中记单组会启动组间休息，Android 前台可震动提醒，网页/苹果/Windows 端支持屏幕常亮与结束提示音。 |
| 饮食 | 输入“燕麦40克、牛奶250毫升、苹果一个”，核对份量后保存。未知食物可手填营养标签。常吃餐和每日习惯可自行设置。 |
| 身体 | 比较围度、近期训练部位和体重趋势。体型对比临时读取两张照片，关闭后不保留。 |
| 日历 | 按日期补记训练，查看月度训练量、动作进展、饮食与运动统计。 |

热身组和器械辅助重量不计入容量。递减组计入容量，不作为加重依据。训练建议按同名动作比较，使用不同器械时建议在动作名中标明。出现疼痛或不适时停止训练，不要勉强加量。

## 估算说明

- 填写成人身体资料后，按 [Mifflin–St Jeor 公式](https://pubmed.ncbi.nlm.nih.gov/2305711/)估算静息能量消耗。原研究年龄为 19 至 78 岁，18 岁的估算超出该范围。应用不自动设置减脂缺口。特殊健康情形请咨询专业人士。
- 活动系数、基线 3,000 步、默认步长 70 厘米都是估算假设。步数手填。若计步设备包含跑步机步数，会按已知距离估算并扣除重叠部分。力量训练按时长和所选平均强度估算净消耗，跑步机仅支持步行估算。
- 饮食数据参考 [USDA FoodData Central 的 SR Legacy 数据集](https://fdc.nal.usda.gov/download-datasets/)。中文别名和常用份量是近似值。自制菜和外卖请拆分食材、用油和酱汁。缺失的营养项不会被当作已知数值。
- 确认全天饮食并补齐力量时长后才展示估计收支。剩余参考摄入与全天估计缺口含义不同。所有结果仅用于记录和回顾，不能代替医学评估或个体处方。

## 隐私与存储

Android 应用不申请联网权限，仅声明震动权限；Windows 独立版仅监听本地回环地址 `127.0.0.1:41739` 并通过 CSP 禁止外部连接。网页版无远程脚本、广告或分析服务，通过 Service Worker 在本机缓存静态资源以支持离线访问。

日记和本机安全副本保存在应用或浏览器的本地存储中，不会自动同步。网页托管方仍可收到常规页面访问请求。同一浏览器中同源页面可共享本地存储，请使用自己信任的站点或独立域名。

备份为明文 JSON，可能包含身体资料、历史估算参数、习惯和训练笔记，不要随源码或截图上传。关闭估算会保留以往日记中的计算参数。删除应用或清除网站数据会清除本地记录，请单独保管已导出的备份。

## 从源码构建

### Android

准备 Python 3.10+、JDK 17、Android SDK Platform 35 和 Build Tools 35.0.0，设置 `JAVA_HOME` 与 `ANDROID_HOME` 后在仓库根目录运行：

```sh
# 首次构建：在 ~/.lianji-community 生成独立签名材料
python android/build.py --init-key

# 后续构建：沿用同一套签名材料
python android/build.py
```

可用 `LIANJI_KEY_DIR` 指定仓库外的私有目录。密钥与密码文件须一起安全备份，禁止提交。产物为 `dist/Lianji.apk`，脚本会验证签名、对齐及内嵌页面一致性。发布更新时保留包名和签名，递增 `android/AndroidManifest.xml` 中的版本号。

### Windows

Windows 系统自带 .NET Framework 4.x 编译环境（`csc.exe`），安装 Python 3.10+ 后在仓库根目录运行：

```sh
python windows/build.py
```

脚本会编译 `windows/dist/Lianji.exe`（内嵌 `index.html`、`manifest.webmanifest` 与应用图标），并自动运行 `--self-test` 校验本地 HTTP 响应、CSP 头和内嵌资源一致性。

## 发布

发布自己的分支或版本前，检查 `index.html` 中的 `feedbackRepo`（格式为 `所有者/仓库名`），确认目标仓库已启用 Issues 后再重新构建 Android / Windows 安装包，并同步更新 `sw.js` 中的缓存版本号。无需在源码中保存 GitHub 令牌。

仓库只提交源码、图标、文档和示例截图；签名密钥、安装包与 `.exe` 产物仅放在 Release 附件中，并附带 `SHA256SUMS.txt`。

## 开源协议

本项目基于 [MIT License](LICENSE) 开源。
