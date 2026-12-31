#!/usr/bin/env python3
"""写入演示数据：1 张工单、4 块缸体，每种状态各一块。只用于演示环境，网站上没有删除功能。

通过 API 写入，不直接写数据库：不能跳工序、超差自动挂起等规则由软件自己检查。
可以重复运行：先查缸体做到哪一步，做过的跳过，中断后接着做。
用法：load-demo-data.py <API 的地址>
- K8s：由 deploy/ansible/demo-data.yaml 在控制节点上启动，因为集群外面连不到 API
- Docker 快速启动：由 deploy/docker/compose.yaml 的 demo 服务启动
"""
import json
import sys
import urllib.error
import urllib.request
from datetime import datetime, timedelta, timezone

API = sys.argv[1].rstrip("/") if len(sys.argv) > 1 else "http://127.0.0.1:5054"

WORK_ORDER = {
    "orderNumber": "WO-20261129-001",   # 和 back/src/EngineTrace.Api/*.http 用的工单相同
    "productModel": "HR10",
    "plannedQuantity": 10,
    "routingCode": "EB-HR10-V1",        # 来自 deploy/db/master-data.sql
}

# 工序：编号、设备、用时（分钟）
OPERATIONS = [
    ("OP10", "MC-10", 6), ("OP20", "MC-20", 8), ("OP30", "MC-30", 7), ("OP40", "MC-40", 9),
    ("OP50", "WS-50", 4), ("OP60", "LT-60", 3), ("OP70", "TM-70", 5), ("OP80", "RG-80", 4),
    ("OP90", "CT-90", 10), ("OP100", "MC-100", 6), ("OP110", "MC-110", 9), ("OP120", "MC-120", 7),
    ("OP130", "HN-130", 8), ("OP140", "WS-140", 5), ("OP150", "MS-150", 4), ("OP160", "LT-160", 4),
    ("OP170", "IS-170", 5), ("OP180", "SC-180", 1),
]
MINUTES_BETWEEN_OPERATIONS = 2
INSPECTOR = "E2001"   # 只有质检员能做 OP170 和判报废

TORQUES = [52.4, 53.1, 52.8, 51.9, 52.6, 53.4, 52.2, 52.9, 53.0, 52.5]
ANGLES = [90.5, 89.2, 90.1, 88.7, 91.0, 89.8, 90.3, 88.9, 90.6, 89.5]

# 测量值。必须报全工艺路线里定义的每一项，否则 API 会拒绝
GOOD_VALUES = {
    "OP50": {"清洗液温度": 60, "清洗压力": 12},
    "OP60": {"油道泄漏": 1.2, "水道泄漏": 0.8},
    "OP70": {f"螺栓 {i} 扭矩": v for i, v in enumerate(TORQUES, 1)}
          | {f"螺栓 {i} 角度": v for i, v in enumerate(ANGLES, 1)},
    "OP90": {"预热温度": 117, "喷涂时间": 45},
    "OP130": {"缸孔 1 等级": "A", "缸孔 2 等级": "B", "缸孔 3 等级": "B", "缸孔 4 等级": "A"},
    "OP150": {"缸孔 1 直径": 80.004, "缸孔 2 直径": 80.002, "缸孔 3 直径": 79.998,
              "缸孔 4 直径": 80.005, "曲轴孔直径": 62.001},
    "OP160": {"最终泄漏": 0.6},
}

# last：做到哪道工序；changes：和 GOOD_VALUES 不同的测量值；hours_ago：几小时前开始加工
BLOCKS = [
    {"sn": "SN-107", "batch": "CB-20261210-A", "operator": "E1001", "hours_ago": 8,
     "last": "OP180", "rack": "RK-007"},
    # OP60 油道泄漏超过上限 2.0 → 挂起 → 质检员判报废
    {"sn": "SN-201", "batch": "CB-20261210-B", "operator": "E1001", "hours_ago": 5,
     "last": "OP60", "changes": {"油道泄漏": 3.5}, "scrap": True},
    # OP150 缸孔 3 直径超过上限 80.010 → 挂起，等待处置
    {"sn": "SN-202", "batch": "CB-20261210-B", "operator": "E1002", "hours_ago": 4,
     "last": "OP150", "changes": {"缸孔 3 直径": 80.014}},
    {"sn": "SN-301", "batch": "CB-20261210-C", "operator": "E1002", "hours_ago": 1,
     "last": "OP40"},
]

changes = 0   # 这次写入了几次


def call(method, path, body=None, accept=()):
    """调用 API，返回 (状态码, 内容)。accept 以外的错误码会让脚本停止，并显示 API 给出的原因。"""
    global changes
    request = urllib.request.Request(
        API + path, method=method,
        data=None if body is None else json.dumps(body).encode(),
        headers={"Content-Type": "application/json"})
    try:
        with urllib.request.urlopen(request, timeout=30) as response:
            status, text = response.status, response.read()
    except urllib.error.HTTPError as error:
        status, text = error.code, error.read()
        if status not in accept:
            sys.exit(f"{method} {path} 失败，状态码 {status}：{text.decode(errors='replace')}")
    except OSError as error:
        sys.exit(f"连不上 API {API}：{error}")

    if method == "POST" and status < 300:
        changes += 1
    return status, json.loads(text) if text else None


def parameters(operation, overrides):
    values = GOOD_VALUES.get(operation, {})
    return [{"name": name, "textValue" if isinstance(value, str) else "value": value}
            for name, value in ((n, overrides.get(n, v)) for n, v in values.items())]


def load_block(block):
    path = f"/engine-blocks/{block['sn']}"
    status, trace = call("GET", f"{path}/trace", accept=(404,))
    if status == 404:
        call("POST", "/engine-blocks", {
            "workOrderNumber": WORK_ORDER["orderNumber"],
            "serialNumber": block["sn"],
            "castingBatchNumber": block["batch"]})
        _, trace = call("GET", f"{path}/trace")

    # 只继续加工生产中的缸体；挂起、报废、已放行的不能再加工
    if trace["status"] == "InProduction":
        done = {operation["operationCode"]: operation for operation in trace["operations"]}
        # 自己指定时间，否则所有工序会在一秒内完成
        clock = datetime.now(timezone.utc).replace(microsecond=0) - timedelta(hours=block["hours_ago"])

        for code, equipment, minutes in OPERATIONS:
            record = done.get(code)
            if record is None:
                call("POST", f"{path}/operations/{code}/start", {
                    "equipmentCode": equipment,
                    "employeeNumber": INSPECTOR if code == "OP170" else block["operator"],
                    "startedAt": clock.isoformat()})
            else:
                clock = datetime.fromisoformat(record["startedAt"])

            if record is None or record["endedAt"] is None:
                clock += timedelta(minutes=minutes)
                body = {"endedAt": clock.isoformat(),
                        "parameters": parameters(code, block.get("changes", {}))}
                if code == "OP170":
                    body["manualResult"] = "OK"
                call("POST", f"{path}/operations/{code}/complete", body)
            else:
                clock = datetime.fromisoformat(record["endedAt"])

            if code == block["last"]:
                break
            clock += timedelta(minutes=MINUTES_BETWEEN_OPERATIONS)

        if "rack" in block:
            call("POST", f"{path}/release", {"rackNumber": block["rack"]})
        _, trace = call("GET", f"{path}/trace")

    if block.get("scrap") and trace["status"] == "OnHold":
        call("POST", f"{path}/scrap", {"employeeNumber": INSPECTOR})
        _, trace = call("GET", f"{path}/trace")

    print(f"{block['sn']}: {trace['status']}, {len(trace['operations'])} operations")


call("POST", "/work-orders", WORK_ORDER, accept=(409,))   # 409 = 工单已存在
for demo_block in BLOCKS:
    load_block(demo_block)
print(f"changes: {changes}")   # demo-data.yaml 用这一行判断有没有改动
