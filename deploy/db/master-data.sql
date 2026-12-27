-- 演示环境的主数据：工艺路线（18 道工序、36 个参数）、设备、人员
-- 从开发库导出，内容来自 DevDataSeeder；只用于演示和测试环境，正式工厂要换成自己的主数据
--
-- 执行顺序：先执行 migrate.sql 建表，再执行本文件
-- 可以重复执行：已存在的行会跳过（ON CONFLICT DO NOTHING），不会覆盖已有数据
-- 不含工单：工单通过接口 POST /work-orders 导入，routingCode 填 EB-HR10-V1
SET client_encoding = 'UTF8';

BEGIN;

INSERT INTO public.employees (id, employee_number, given_name, role, family_name) VALUES ('199d457b-dae6-4ea9-96ac-2897055879ec', 'E3001', 'Hugo', 'PatrolInspector', 'Thomas') ON CONFLICT DO NOTHING;
INSERT INTO public.employees (id, employee_number, given_name, role, family_name) VALUES ('2f1258f2-a7b4-4d42-bedf-cb540c7a4446', 'E2001', 'Chloé', 'Inspector', 'Dubois') ON CONFLICT DO NOTHING;
INSERT INTO public.employees (id, employee_number, given_name, role, family_name) VALUES ('9000cd3e-a552-4fda-8e21-d50df0777ede', 'E1001', 'Lucas', 'Operator', 'Martin') ON CONFLICT DO NOTHING;
INSERT INTO public.employees (id, employee_number, given_name, role, family_name) VALUES ('968ce322-7dc9-4cea-95df-74344875dcf5', 'E4001', 'Léa', 'ProcessEngineer', 'Petit') ON CONFLICT DO NOTHING;
INSERT INTO public.employees (id, employee_number, given_name, role, family_name) VALUES ('b1cc2da1-cfd6-4476-958b-b6fe63c9262b', 'E1002', 'Emma', 'Operator', 'Bernard') ON CONFLICT DO NOTHING;
INSERT INTO public.equipment (id, code, name, type) VALUES ('09860a4a-e7fc-4554-9e46-112c42529e4f', 'LT-60', 'OP60 中间试漏机', 'LeakTester') ON CONFLICT DO NOTHING;
INSERT INTO public.equipment (id, code, name, type) VALUES ('223c5669-ac40-4c90-afdf-d0df190c6a72', 'MC-120', 'OP120 精镗加工中心', 'MachiningCenter') ON CONFLICT DO NOTHING;
INSERT INTO public.equipment (id, code, name, type) VALUES ('24ed2a8d-e1b8-4dbf-9a24-deefafa1bda9', 'HN-130', 'OP130 珩磨机', 'HoningMachine') ON CONFLICT DO NOTHING;
INSERT INTO public.equipment (id, code, name, type) VALUES ('2c7dc52d-e5bb-4470-9cda-78c2562d448d', 'MC-10', 'OP10 加工中心（含激光打码）', 'MachiningCenter') ON CONFLICT DO NOTHING;
INSERT INTO public.equipment (id, code, name, type) VALUES ('314ad686-22e1-40fb-a149-52763e377908', 'MC-110', 'OP110 加工中心', 'MachiningCenter') ON CONFLICT DO NOTHING;
INSERT INTO public.equipment (id, code, name, type) VALUES ('3735a10d-4a1f-4cbd-b3de-cf14ed586f58', 'MC-20', 'OP20 加工中心', 'MachiningCenter') ON CONFLICT DO NOTHING;
INSERT INTO public.equipment (id, code, name, type) VALUES ('3ae54579-30f3-4534-a9e7-2ab183906640', 'IS-170', 'OP170 检验台', 'InspectionStation') ON CONFLICT DO NOTHING;
INSERT INTO public.equipment (id, code, name, type) VALUES ('43928c7c-8368-4296-bbe8-0224c803380a', 'MC-30', 'OP30 加工中心', 'MachiningCenter') ON CONFLICT DO NOTHING;
INSERT INTO public.equipment (id, code, name, type) VALUES ('49a6309c-94b7-4ee0-9319-117c7e020e91', 'WS-50', 'OP50 中间清洗机', 'Washer') ON CONFLICT DO NOTHING;
INSERT INTO public.equipment (id, code, name, type) VALUES ('85fda740-aa45-4226-8930-f020f927238e', 'MC-40', 'OP40 加工中心', 'MachiningCenter') ON CONFLICT DO NOTHING;
INSERT INTO public.equipment (id, code, name, type) VALUES ('8645c2de-1980-4497-b374-675de4a4865e', 'RG-80', 'OP80 缸孔粗化专机', 'RougheningMachine') ON CONFLICT DO NOTHING;
INSERT INTO public.equipment (id, code, name, type) VALUES ('8dbfa725-9575-4610-98b6-c1b29c5f2d35', 'SC-180', 'OP180 最终扫码站', 'ScanStation') ON CONFLICT DO NOTHING;
INSERT INTO public.equipment (id, code, name, type) VALUES ('9f6c4126-2530-480f-9210-c391e028741f', 'MC-100', 'OP100 加工中心', 'MachiningCenter') ON CONFLICT DO NOTHING;
INSERT INTO public.equipment (id, code, name, type) VALUES ('aa4103af-8b3b-4fc8-b35f-fd6eb8876442', 'LT-160', 'OP160 最终试漏机（含压装）', 'LeakTester') ON CONFLICT DO NOTHING;
INSERT INTO public.equipment (id, code, name, type) VALUES ('b1a84fc2-399a-4d84-87eb-d21ed7cc8bc4', 'MS-150', 'OP150 自动测量站', 'MeasuringStation') ON CONFLICT DO NOTHING;
INSERT INTO public.equipment (id, code, name, type) VALUES ('b22b49b8-34f3-4be6-83f9-f8556579f3de', 'CT-90', 'OP90 缸孔喷涂设备', 'CoatingMachine') ON CONFLICT DO NOTHING;
INSERT INTO public.equipment (id, code, name, type) VALUES ('dc2a0e29-4dc7-49e5-babb-e6303ccca799', 'WS-140', 'OP140 最终清洗机', 'Washer') ON CONFLICT DO NOTHING;
INSERT INTO public.equipment (id, code, name, type) VALUES ('e790ea4a-70e9-41a4-bc3f-4ec9a39bae12', 'TM-70', 'OP70 多轴拧紧机', 'TighteningMachine') ON CONFLICT DO NOTHING;
INSERT INTO public.routings (id, code, name) VALUES ('8e38d52b-0d29-4a6d-b2ee-365126fb6e21', 'EB-HR10-V1', 'HR10 缸体机加工线') ON CONFLICT DO NOTHING;
INSERT INTO public.routing_operations (sequence, routing_id, operation_code, name, recording_mode, equipment_type) VALUES (10, '8e38d52b-0d29-4a6d-b2ee-365126fb6e21', 'OP10', '定基准、粗铣底面和止推面，生成 SN 并激光打码', 'HistoryOnly', 'MachiningCenter') ON CONFLICT DO NOTHING;
INSERT INTO public.routing_operations (sequence, routing_id, operation_code, name, recording_mode, equipment_type) VALUES (20, '8e38d52b-0d29-4a6d-b2ee-365126fb6e21', 'OP20', '粗加工前端面、顶面，粗镗缸孔', 'HistoryOnly', 'MachiningCenter') ON CONFLICT DO NOTHING;
INSERT INTO public.routing_operations (sequence, routing_id, operation_code, name, recording_mode, equipment_type) VALUES (30, '8e38d52b-0d29-4a6d-b2ee-365126fb6e21', 'OP30', '粗加工后端面和水道', 'HistoryOnly', 'MachiningCenter') ON CONFLICT DO NOTHING;
INSERT INTO public.routing_operations (sequence, routing_id, operation_code, name, recording_mode, equipment_type) VALUES (40, '8e38d52b-0d29-4a6d-b2ee-365126fb6e21', 'OP40', '钻孔攻丝：轴承盖螺栓孔、油道孔', 'HistoryOnly', 'MachiningCenter') ON CONFLICT DO NOTHING;
INSERT INTO public.routing_operations (sequence, routing_id, operation_code, name, recording_mode, equipment_type) VALUES (50, '8e38d52b-0d29-4a6d-b2ee-365126fb6e21', 'OP50', '中间清洗', 'ParameterRecording', 'Washer') ON CONFLICT DO NOTHING;
INSERT INTO public.routing_operations (sequence, routing_id, operation_code, name, recording_mode, equipment_type) VALUES (60, '8e38d52b-0d29-4a6d-b2ee-365126fb6e21', 'OP60', '中间试漏', 'Measurement', 'LeakTester') ON CONFLICT DO NOTHING;
INSERT INTO public.routing_operations (sequence, routing_id, operation_code, name, recording_mode, equipment_type) VALUES (70, '8e38d52b-0d29-4a6d-b2ee-365126fb6e21', 'OP70', '装主轴承盖，多轴拧紧', 'Measurement', 'TighteningMachine') ON CONFLICT DO NOTHING;
INSERT INTO public.routing_operations (sequence, routing_id, operation_code, name, recording_mode, equipment_type) VALUES (80, '8e38d52b-0d29-4a6d-b2ee-365126fb6e21', 'OP80', '缸孔粗化', 'HistoryOnly', 'RougheningMachine') ON CONFLICT DO NOTHING;
INSERT INTO public.routing_operations (sequence, routing_id, operation_code, name, recording_mode, equipment_type) VALUES (90, '8e38d52b-0d29-4a6d-b2ee-365126fb6e21', 'OP90', '预热、缸孔喷涂、冷却', 'ParameterRecording', 'CoatingMachine') ON CONFLICT DO NOTHING;
INSERT INTO public.routing_operations (sequence, routing_id, operation_code, name, recording_mode, equipment_type) VALUES (100, '8e38d52b-0d29-4a6d-b2ee-365126fb6e21', 'OP100', '精铣顶面，缸孔上沿倒角', 'HistoryOnly', 'MachiningCenter') ON CONFLICT DO NOTHING;
INSERT INTO public.routing_operations (sequence, routing_id, operation_code, name, recording_mode, equipment_type) VALUES (110, '8e38d52b-0d29-4a6d-b2ee-365126fb6e21', 'OP110', '精加工曲轴孔、油封孔、止推面', 'HistoryOnly', 'MachiningCenter') ON CONFLICT DO NOTHING;
INSERT INTO public.routing_operations (sequence, routing_id, operation_code, name, recording_mode, equipment_type) VALUES (120, '8e38d52b-0d29-4a6d-b2ee-365126fb6e21', 'OP120', '精镗缸孔', 'HistoryOnly', 'MachiningCenter') ON CONFLICT DO NOTHING;
INSERT INTO public.routing_operations (sequence, routing_id, operation_code, name, recording_mode, equipment_type) VALUES (130, '8e38d52b-0d29-4a6d-b2ee-365126fb6e21', 'OP130', '珩磨、分级', 'ParameterRecording', 'HoningMachine') ON CONFLICT DO NOTHING;
INSERT INTO public.routing_operations (sequence, routing_id, operation_code, name, recording_mode, equipment_type) VALUES (140, '8e38d52b-0d29-4a6d-b2ee-365126fb6e21', 'OP140', '最终清洗', 'HistoryOnly', 'Washer') ON CONFLICT DO NOTHING;
INSERT INTO public.routing_operations (sequence, routing_id, operation_code, name, recording_mode, equipment_type) VALUES (150, '8e38d52b-0d29-4a6d-b2ee-365126fb6e21', 'OP150', '测量：曲轴孔、缸孔、缸孔气孔', 'Measurement', 'MeasuringStation') ON CONFLICT DO NOTHING;
INSERT INTO public.routing_operations (sequence, routing_id, operation_code, name, recording_mode, equipment_type) VALUES (160, '8e38d52b-0d29-4a6d-b2ee-365126fb6e21', 'OP160', '装堵塞、最终试漏', 'Measurement', 'LeakTester') ON CONFLICT DO NOTHING;
INSERT INTO public.routing_operations (sequence, routing_id, operation_code, name, recording_mode, equipment_type) VALUES (170, '8e38d52b-0d29-4a6d-b2ee-365126fb6e21', 'OP170', '裂纹检测、最终目视检查', 'ManualJudgment', 'InspectionStation') ON CONFLICT DO NOTHING;
INSERT INTO public.routing_operations (sequence, routing_id, operation_code, name, recording_mode, equipment_type) VALUES (180, '8e38d52b-0d29-4a6d-b2ee-365126fb6e21', 'OP180', '放行，交付装配', 'HistoryOnly', 'ScanStation') ON CONFLICT DO NOTHING;
INSERT INTO public.routing_operation_parameters (name, routing_id, operation_sequence, type, unit, lower_limit, upper_limit) VALUES ('清洗压力', '8e38d52b-0d29-4a6d-b2ee-365126fb6e21', 50, 'Pressure', 'bar', NULL, NULL) ON CONFLICT DO NOTHING;
INSERT INTO public.routing_operation_parameters (name, routing_id, operation_sequence, type, unit, lower_limit, upper_limit) VALUES ('清洗液温度', '8e38d52b-0d29-4a6d-b2ee-365126fb6e21', 50, 'Temperature', '°C', NULL, NULL) ON CONFLICT DO NOTHING;
INSERT INTO public.routing_operation_parameters (name, routing_id, operation_sequence, type, unit, lower_limit, upper_limit) VALUES ('水道泄漏', '8e38d52b-0d29-4a6d-b2ee-365126fb6e21', 60, 'LeakRate', 'cc/min', NULL, 2.000000) ON CONFLICT DO NOTHING;
INSERT INTO public.routing_operation_parameters (name, routing_id, operation_sequence, type, unit, lower_limit, upper_limit) VALUES ('油道泄漏', '8e38d52b-0d29-4a6d-b2ee-365126fb6e21', 60, 'LeakRate', 'cc/min', NULL, 2.000000) ON CONFLICT DO NOTHING;
INSERT INTO public.routing_operation_parameters (name, routing_id, operation_sequence, type, unit, lower_limit, upper_limit) VALUES ('螺栓 1 角度', '8e38d52b-0d29-4a6d-b2ee-365126fb6e21', 70, 'BoltAngle', '°', 85.000000, 95.000000) ON CONFLICT DO NOTHING;
INSERT INTO public.routing_operation_parameters (name, routing_id, operation_sequence, type, unit, lower_limit, upper_limit) VALUES ('螺栓 1 扭矩', '8e38d52b-0d29-4a6d-b2ee-365126fb6e21', 70, 'BoltTorque', 'N·m', 50.000000, 55.000000) ON CONFLICT DO NOTHING;
INSERT INTO public.routing_operation_parameters (name, routing_id, operation_sequence, type, unit, lower_limit, upper_limit) VALUES ('螺栓 10 角度', '8e38d52b-0d29-4a6d-b2ee-365126fb6e21', 70, 'BoltAngle', '°', 85.000000, 95.000000) ON CONFLICT DO NOTHING;
INSERT INTO public.routing_operation_parameters (name, routing_id, operation_sequence, type, unit, lower_limit, upper_limit) VALUES ('螺栓 10 扭矩', '8e38d52b-0d29-4a6d-b2ee-365126fb6e21', 70, 'BoltTorque', 'N·m', 50.000000, 55.000000) ON CONFLICT DO NOTHING;
INSERT INTO public.routing_operation_parameters (name, routing_id, operation_sequence, type, unit, lower_limit, upper_limit) VALUES ('螺栓 2 角度', '8e38d52b-0d29-4a6d-b2ee-365126fb6e21', 70, 'BoltAngle', '°', 85.000000, 95.000000) ON CONFLICT DO NOTHING;
INSERT INTO public.routing_operation_parameters (name, routing_id, operation_sequence, type, unit, lower_limit, upper_limit) VALUES ('螺栓 2 扭矩', '8e38d52b-0d29-4a6d-b2ee-365126fb6e21', 70, 'BoltTorque', 'N·m', 50.000000, 55.000000) ON CONFLICT DO NOTHING;
INSERT INTO public.routing_operation_parameters (name, routing_id, operation_sequence, type, unit, lower_limit, upper_limit) VALUES ('螺栓 3 角度', '8e38d52b-0d29-4a6d-b2ee-365126fb6e21', 70, 'BoltAngle', '°', 85.000000, 95.000000) ON CONFLICT DO NOTHING;
INSERT INTO public.routing_operation_parameters (name, routing_id, operation_sequence, type, unit, lower_limit, upper_limit) VALUES ('螺栓 3 扭矩', '8e38d52b-0d29-4a6d-b2ee-365126fb6e21', 70, 'BoltTorque', 'N·m', 50.000000, 55.000000) ON CONFLICT DO NOTHING;
INSERT INTO public.routing_operation_parameters (name, routing_id, operation_sequence, type, unit, lower_limit, upper_limit) VALUES ('螺栓 4 角度', '8e38d52b-0d29-4a6d-b2ee-365126fb6e21', 70, 'BoltAngle', '°', 85.000000, 95.000000) ON CONFLICT DO NOTHING;
INSERT INTO public.routing_operation_parameters (name, routing_id, operation_sequence, type, unit, lower_limit, upper_limit) VALUES ('螺栓 4 扭矩', '8e38d52b-0d29-4a6d-b2ee-365126fb6e21', 70, 'BoltTorque', 'N·m', 50.000000, 55.000000) ON CONFLICT DO NOTHING;
INSERT INTO public.routing_operation_parameters (name, routing_id, operation_sequence, type, unit, lower_limit, upper_limit) VALUES ('螺栓 5 角度', '8e38d52b-0d29-4a6d-b2ee-365126fb6e21', 70, 'BoltAngle', '°', 85.000000, 95.000000) ON CONFLICT DO NOTHING;
INSERT INTO public.routing_operation_parameters (name, routing_id, operation_sequence, type, unit, lower_limit, upper_limit) VALUES ('螺栓 5 扭矩', '8e38d52b-0d29-4a6d-b2ee-365126fb6e21', 70, 'BoltTorque', 'N·m', 50.000000, 55.000000) ON CONFLICT DO NOTHING;
INSERT INTO public.routing_operation_parameters (name, routing_id, operation_sequence, type, unit, lower_limit, upper_limit) VALUES ('螺栓 6 角度', '8e38d52b-0d29-4a6d-b2ee-365126fb6e21', 70, 'BoltAngle', '°', 85.000000, 95.000000) ON CONFLICT DO NOTHING;
INSERT INTO public.routing_operation_parameters (name, routing_id, operation_sequence, type, unit, lower_limit, upper_limit) VALUES ('螺栓 6 扭矩', '8e38d52b-0d29-4a6d-b2ee-365126fb6e21', 70, 'BoltTorque', 'N·m', 50.000000, 55.000000) ON CONFLICT DO NOTHING;
INSERT INTO public.routing_operation_parameters (name, routing_id, operation_sequence, type, unit, lower_limit, upper_limit) VALUES ('螺栓 7 角度', '8e38d52b-0d29-4a6d-b2ee-365126fb6e21', 70, 'BoltAngle', '°', 85.000000, 95.000000) ON CONFLICT DO NOTHING;
INSERT INTO public.routing_operation_parameters (name, routing_id, operation_sequence, type, unit, lower_limit, upper_limit) VALUES ('螺栓 7 扭矩', '8e38d52b-0d29-4a6d-b2ee-365126fb6e21', 70, 'BoltTorque', 'N·m', 50.000000, 55.000000) ON CONFLICT DO NOTHING;
INSERT INTO public.routing_operation_parameters (name, routing_id, operation_sequence, type, unit, lower_limit, upper_limit) VALUES ('螺栓 8 角度', '8e38d52b-0d29-4a6d-b2ee-365126fb6e21', 70, 'BoltAngle', '°', 85.000000, 95.000000) ON CONFLICT DO NOTHING;
INSERT INTO public.routing_operation_parameters (name, routing_id, operation_sequence, type, unit, lower_limit, upper_limit) VALUES ('螺栓 8 扭矩', '8e38d52b-0d29-4a6d-b2ee-365126fb6e21', 70, 'BoltTorque', 'N·m', 50.000000, 55.000000) ON CONFLICT DO NOTHING;
INSERT INTO public.routing_operation_parameters (name, routing_id, operation_sequence, type, unit, lower_limit, upper_limit) VALUES ('螺栓 9 角度', '8e38d52b-0d29-4a6d-b2ee-365126fb6e21', 70, 'BoltAngle', '°', 85.000000, 95.000000) ON CONFLICT DO NOTHING;
INSERT INTO public.routing_operation_parameters (name, routing_id, operation_sequence, type, unit, lower_limit, upper_limit) VALUES ('螺栓 9 扭矩', '8e38d52b-0d29-4a6d-b2ee-365126fb6e21', 70, 'BoltTorque', 'N·m', 50.000000, 55.000000) ON CONFLICT DO NOTHING;
INSERT INTO public.routing_operation_parameters (name, routing_id, operation_sequence, type, unit, lower_limit, upper_limit) VALUES ('喷涂时间', '8e38d52b-0d29-4a6d-b2ee-365126fb6e21', 90, 'Duration', 's', NULL, NULL) ON CONFLICT DO NOTHING;
INSERT INTO public.routing_operation_parameters (name, routing_id, operation_sequence, type, unit, lower_limit, upper_limit) VALUES ('预热温度', '8e38d52b-0d29-4a6d-b2ee-365126fb6e21', 90, 'Temperature', '°C', NULL, NULL) ON CONFLICT DO NOTHING;
INSERT INTO public.routing_operation_parameters (name, routing_id, operation_sequence, type, unit, lower_limit, upper_limit) VALUES ('缸孔 1 等级', '8e38d52b-0d29-4a6d-b2ee-365126fb6e21', 130, 'BoreGrade', NULL, NULL, NULL) ON CONFLICT DO NOTHING;
INSERT INTO public.routing_operation_parameters (name, routing_id, operation_sequence, type, unit, lower_limit, upper_limit) VALUES ('缸孔 2 等级', '8e38d52b-0d29-4a6d-b2ee-365126fb6e21', 130, 'BoreGrade', NULL, NULL, NULL) ON CONFLICT DO NOTHING;
INSERT INTO public.routing_operation_parameters (name, routing_id, operation_sequence, type, unit, lower_limit, upper_limit) VALUES ('缸孔 3 等级', '8e38d52b-0d29-4a6d-b2ee-365126fb6e21', 130, 'BoreGrade', NULL, NULL, NULL) ON CONFLICT DO NOTHING;
INSERT INTO public.routing_operation_parameters (name, routing_id, operation_sequence, type, unit, lower_limit, upper_limit) VALUES ('缸孔 4 等级', '8e38d52b-0d29-4a6d-b2ee-365126fb6e21', 130, 'BoreGrade', NULL, NULL, NULL) ON CONFLICT DO NOTHING;
INSERT INTO public.routing_operation_parameters (name, routing_id, operation_sequence, type, unit, lower_limit, upper_limit) VALUES ('缸孔 1 直径', '8e38d52b-0d29-4a6d-b2ee-365126fb6e21', 150, 'Dimension', 'mm', 79.990000, 80.010000) ON CONFLICT DO NOTHING;
INSERT INTO public.routing_operation_parameters (name, routing_id, operation_sequence, type, unit, lower_limit, upper_limit) VALUES ('缸孔 2 直径', '8e38d52b-0d29-4a6d-b2ee-365126fb6e21', 150, 'Dimension', 'mm', 79.990000, 80.010000) ON CONFLICT DO NOTHING;
INSERT INTO public.routing_operation_parameters (name, routing_id, operation_sequence, type, unit, lower_limit, upper_limit) VALUES ('缸孔 3 直径', '8e38d52b-0d29-4a6d-b2ee-365126fb6e21', 150, 'Dimension', 'mm', 79.990000, 80.010000) ON CONFLICT DO NOTHING;
INSERT INTO public.routing_operation_parameters (name, routing_id, operation_sequence, type, unit, lower_limit, upper_limit) VALUES ('缸孔 4 直径', '8e38d52b-0d29-4a6d-b2ee-365126fb6e21', 150, 'Dimension', 'mm', 79.990000, 80.010000) ON CONFLICT DO NOTHING;
INSERT INTO public.routing_operation_parameters (name, routing_id, operation_sequence, type, unit, lower_limit, upper_limit) VALUES ('曲轴孔直径', '8e38d52b-0d29-4a6d-b2ee-365126fb6e21', 150, 'Dimension', 'mm', 61.995000, 62.008000) ON CONFLICT DO NOTHING;
INSERT INTO public.routing_operation_parameters (name, routing_id, operation_sequence, type, unit, lower_limit, upper_limit) VALUES ('最终泄漏', '8e38d52b-0d29-4a6d-b2ee-365126fb6e21', 160, 'LeakRate', 'cc/min', NULL, 1.000000) ON CONFLICT DO NOTHING;

COMMIT;
