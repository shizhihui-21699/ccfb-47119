# 竞技体操难度分(D 分)计算服务

用 C# / .NET 11 实现的竞技体操难度分计算服务。裁判按完成顺序录入一套动作中的每个元素,
服务输出难度价值、组别要求分、连接价值及完整计分明细。

当前实现 **男子单杠(MAG Horizontal Bar,器械代码 `HB`)** 的规则与演示难度表
(42 个元素,覆盖动作组 I–IV)。难度表为演示样本,数据结构可直接替换为官方难度表。

## 评分规则(单杠)

D 分 = **难度价值 + 组别要求分 + 连接价值**

### 1. 难度价值(7 + 1)

- 只取 **7 个最高难度的不重复元素**(同难度按出场先后取舍);
- **下法强制占第 8 席**,即使其难度低于未入选元素也必须计入;
- 同一元素重复完成时**只取第一次**:重复出现不计难度价值,也不参与任何连接;
- 难度价值:A=0.1,B=0.2,…,I=0.9(每高一级 +0.1)。

### 2. 组别要求(满分 2.0)

| 组别 | 内容 | 要求 |
|---|---|---|
| I | 长半径回环与转体 | 至少 1 个,满足 +0.5,缺失扣 0.5 |
| II | 飞行元素(脱手再握) | 同上 |
| III | 近杠回环与飞行 | 同上 |
| IV | 下法 | 必须有下法,否则扣 0.5 且难度价值无下法一席 |

### 3. 连接价值(只认直接连接)

连接规则实现为可扩展的 `IConnectionRule`,默认两条:

- 飞行 + 飞行:D+D(及以上)= **0.1**;任一方为 E 及以上 = **0.2**;
- 组 III 元素 + 飞行元素:D+D = **0.1**,D+E(及以上)= **0.2**。

**断链条件**(满足任一即不产生连接价值,并在 `issues` 中说明):

- 后一元素录入时标记 `pauseBefore: true`(中间有停顿/中断);
- 两个有效元素之间存在被忽略的插入元素(未知编号、空编号或重复元素)。

下法不参与连接。一对相邻元素最多命中一条规则。

## 项目结构

```
src/GymnasticsDifficulty/          领域库(无框架依赖)
  Domain/                          领域模型:Difficulty、ElementGroup、ElementDefinition、Routine
  Data/                            难度表:嵌入 JSON + IElementCatalogProvider
  Scoring/                         计分核心:DifficultyScoreService、IConnectionRule、结果模型
src/GymnasticsDifficulty.Api/      ASP.NET Core Minimal API 宿主
tests/GymnasticsDifficulty.Tests/  xUnit 测试(12 个,覆盖全部计分规则与边界)
samples/                           示例请求
```

## 构建与测试

```bash
dotnet build
dotnet test
```

## 运行服务

```bash
dotnet run --project src/GymnasticsDifficulty.Api
# 监听 http://localhost:5080
```

- `GET /` — 服务信息与支持的器械;
- `POST /score` — 计算 D 分。

```bash
curl -X POST http://localhost:5080/score \
  -H "Content-Type: application/json" \
  -d @samples/routine-full.json
```

请求体:

```json
{
  "apparatus": "HB",
  "gymnastId": "G-001",
  "elements": [
    { "code": "HB-III-07" },
    { "code": "HB-II-02", "pauseBefore": false },
    { "code": "HB-IV-10" }
  ]
}
```

响应关键字段:

- `totalDifficultyScore` — 最终 D 分;
- `elementDifficultyValue` / `groupRequirementValue` / `connectionValue` — 三个组成部分;
- `countedElements` — 实际计入的 8 个元素(7 + 下法),含顺序号与难度分;
- `groupRequirements` — 四个组别的满足情况与扣分;
- `connectionAwards` — 每条连接加分及命中的规则;
- `issues` — 重复、停顿断链、未知编号、缺下法等非致命问题明细。

错误处理:不支持的器械 / 空成套返回 400;所有元素均无法识别返回 422;
可继续计分的问题不报错,写入 `issues`。

## 扩展点

- **换官方难度表**:替换 `src/GymnasticsDifficulty/Data/horizontal-bar-elements.json`,
  或实现新的 `IElementCatalogProvider`(如数据库/远程配置);
- **加器械**:新增目录 JSON 与该器械的 `IConnectionRule` 集合,通过构造函数注入 `DifficultyScoreService`;
- **改规则**(如计入元素个数、连接分值):常量集中在 `DifficultyScoreService`,
  连接规则新增 `IConnectionRule` 实现即可,无需改扫描逻辑。
