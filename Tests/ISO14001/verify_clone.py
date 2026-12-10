"""Check copy fidelity, EF metadata and project wiring without a database."""
from pathlib import Path
import re
import xml.etree.ElementTree as ET

ROOT = Path(__file__).resolve().parents[2]


def convert(text):
    for old, new in [
        ("_01_ISOAuditDocs", "_09_ISO14001Docs"),
        ("01_ISOAuditDocs", "09_ISO14001Docs"),
        ("dt201", "dt209"), ("f201", "f209"), ("uc201", "uc209"),
        ("Iso201", "Iso209"), ("Folder201", "Folder209"),
        ("DocTypes201", "DocTypes209"), ('"201"', '"209"'),
        ("201DocTypes", "209DocTypes"), ("[201]", "[209]"),
        ("ISO組", "ISO14001組"), ("ISO文件", "ISO14001文件"),
        ("ISO 17025", "ISO14001"),
        ("TPConfigs.FolderCalibCert", "TPConfigs.Folder209CalibCert"),
    ]:
        text = text.replace(old, new)
    return text


ui = ROOT / "KnowledgeSystem/Views/02_StandardsAndTechs/01_ISOAuditDocs"
sources = list(ui.glob("*")) + list((ROOT / "BusinessLayer/dt201").glob("*.cs"))
sources += list((ROOT / "DataAccessLayer").glob("dt201_*.cs"))
sources += [ROOT / "KnowledgeSystem/Helpers/Iso201Permission.cs"]
removed = ("UpdateUsrReq", "ReqUpdateDocs", "Adv_CalibAtts", "NotifyCalibCert", "RecordCode")
sources = [p for p in sources if not any(name in p.name for name in removed)]
assert len(sources) == 44
for source in sources:
    target = ROOT / convert(source.relative_to(ROOT).as_posix())
    if source.name not in ("uc201_AuditISOMain.cs", "uc201_AuditISOMain.Designer.cs",
                           "f201_AddRangeAtts.cs", "f201_AddRangeAtts.Designer.cs", "f201_AddRangeAtts.resx",
                           "f201_AddAttachment.cs", "f201_AddAttachment.Designer.cs",
                           "dt201_FormsBUS.cs", "dt201_BaseBUS.cs", "dt201_Base.cs", "dt201_Forms.cs", "Iso201Permission.cs", "f201_AddNode.Designer.cs", "uc201_ExpiredDocs.Designer.cs", "f201_AddNode.cs", "f201_SignDoc_Info.cs", "f201_SignDoc_Info.Designer.cs",
                           "f201_AuditDoc_Info.cs", "f201_AuditDoc_Info.Designer.cs", "uc201_ApprovalProgress.cs", "uc201_ApprovalProgress.Designer.cs", "uc201_DigitalSignature.cs", "uc201_DigitalSignature.Designer.cs", "uc201_ExpiredDocs.cs"):
        assert target.read_text(encoding="utf-8-sig") == convert(source.read_text(encoding="utf-8-sig")), target
    if target.suffix == ".cs":
        assert not re.search(r"\b(?:SqlCommand|SqlQuery|ExecuteSqlCommand|ExecuteSqlRaw|SqlConnection)\b", target.read_text(encoding="utf-8-sig")), target
print("PASS: retained files match 201 except the 209 customizations and regression fixes; no runtime SQL added.")

for path in (ROOT / "KnowledgeSystem/Views/02_StandardsAndTechs/09_ISO14001Docs").glob("*.cs"):
    assert not re.search(r"Convert\.ToInt16\([^;\n]*(?:GetRowCellValue|[iI]d)", path.read_text(encoding="utf-8-sig")), path
print("PASS: record identifiers in 209 are no longer narrowed to Int16.")

target_ui = ROOT / "KnowledgeSystem/Views/02_StandardsAndTechs/09_ISO14001Docs"
for path in target_ui.glob("*.cs"):
    assert not re.search(r"Calib|Clib|Watermark|watermark|ItemSendNote|itemSendNote|f00_SendNoteSystem|7820", path.read_text(encoding="utf-8-sig")), path
assert not list(target_ui.glob("uc209_Adv_CalibAtts.*"))
assert not (ROOT / "KnowledgeSystem/AppResources/f209_NotifyCalibCert.html").exists()
project_text = (ROOT / "KnowledgeSystem/KnowledgeSystem.csproj").read_text(encoding="utf-8-sig")
assert "uc209_Adv_CalibAtts" not in project_text
assert "f209_NotifyCalibCert" not in project_text
assert "Folder209CalibCert" not in (ROOT / "KnowledgeSystem/Helpers/TPConfigs.cs").read_text(encoding="utf-8-sig")
print("PASS: calibration options, watermark and calibration Notes removed from 209.")

designer = (ROOT / "KnowledgeSystem/Views/02_StandardsAndTechs/09_ISO14001Docs/uc209_AuditISOMain.Designer.cs").read_text(encoding="utf-8-sig")
assert 'this.barCbbDepts.Caption = "責任單位";' in designer
columns = [
    ("treeListColumn4", "對應條文"), ("treeListColumn1", "文件編號"),
    ("tlsColDept", "責任單位"),
    ("treeListColumn2", "中文名稱"), ("treeListColumn6", "越文名稱"),
    ("colDocumentCategory", "文件大類"), ("colNotifyCycle", "通知週期(月)"),
]
for index, (name, caption) in enumerate(columns):
    assert f'this.{name}.Caption = "{caption}";' in designer, caption
    assert f'this.{name}.VisibleIndex = {index};' in designer, caption
print("PASS: 209 document columns match the requested captions and order.")
assert 'this.treeListColumn5.Visible = true;' not in designer

attachment_list = (target_ui / "f209_AuditDoc_Info.Designer.cs").read_text(encoding="utf-8-sig")
assert 'this.gridColumn7.FieldName = "SuggestedUpdateDate";' in attachment_list

root = ET.parse(ROOT / "DataAccessLayer/ModelDocManager.edmx").getroot()
for namespace in ["http://schemas.microsoft.com/ado/2009/11/edm/ssdl", "http://schemas.microsoft.com/ado/2009/11/edm"]:
    tag = "{" + namespace + "}"
    entities = {e.get("Name"): e for e in root.iter(tag + "EntityType")}
    source_names = [name for name in entities if name.startswith("dt201_") and not any(part in name for part in removed)]
    assert len(source_names) == 5
    for name in source_names:
        if name == "dt201_Base":
            source_properties = {e.get("Name") for e in entities[name] if e.tag == tag + "Property"}
            target_properties = {e.get("Name") for e in entities[convert(name)] if e.tag == tag + "Property"}
            assert "IdRecordCode" not in target_properties
            assert {"Articles", "DocumentCategory"} <= target_properties
            assert source_properties - {"IdRecordCode"} <= target_properties
            continue
        target_entity = entities[convert(name)]
        if name == "dt201_Forms":
            suggested_date = target_entity.find(f"{tag}Property[@Name='SuggestedUpdateDate']")
            assert suggested_date is not None and suggested_date.get("Nullable") == "true"
            target_entity.remove(suggested_date)
        original = convert(ET.tostring(entities[name], encoding="unicode"))
        copied = ET.tostring(target_entity, encoding="unicode")
        assert [line.strip() for line in original.splitlines()] == [line.strip() for line in copied.splitlines()], name
print("PASS: five EF6 entities have matching definitions except the documented 209 document fields.")

msbuild = "{http://schemas.microsoft.com/developer/msbuild/2003}"
for project in ["DataAccessLayer/DataAccessLayer.csproj", "BusinessLayer/BusinessLayer.csproj", "KnowledgeSystem/KnowledgeSystem.csproj"]:
    path = ROOT / project
    entries = list(ET.parse(path).getroot().iter())
    for entry in entries:
        include = entry.get("Include", "")
        if any(key in include for key in ["dt201", "f201", "uc201", "Iso201"]) and not any(part in include for part in removed):
            matches = [e for e in entries if e.tag == entry.tag and e.get("Include") == convert(include)]
            assert len(matches) == 1, (project, include)
            dep = entry.find(msbuild + "DependentUpon")
            if dep is not None:
                assert matches[0].find(msbuild + "DependentUpon").text == convert(dep.text)
print("PASS: all project entries, Designer dependencies and resources registered exactly once.")

personnel = (ROOT / "KnowledgeSystem/Views/04_SystemAdministrator/01_Moderator/f401_UserInfo.cs").read_text(encoding="utf-8-sig")
source_events = re.findall(r"dt201_UpdateUsrReqBUS.Instance.Add\(updateReq\);", personnel)
copied_events = re.findall(r"dt201_UpdateUsrReqBUS.Instance.Add\(updateReq\);\s*dt209_UpdateUsrReqBUS.Instance.Add\(new dt209_UpdateUsrReq\s*\{\s*DateCreate = updateReq.DateCreate, IdDept = updateReq.IdDept,\s*IdUsr = updateReq.IdUsr, TypeChange = updateReq.TypeChange,\s*Describe = updateReq.Describe\s*\}\);", personnel)
assert len(source_events) == 5 and len(copied_events) == 0
assert "dt209_UpdateUsrReqBUS" not in personnel
main = (ROOT / "KnowledgeSystem/Views/00_Generals/f00_Main.Designer.cs").read_text(encoding="utf-8-sig")
assert "btnISO14001Docs" not in main
print("PASS: separate ISO14001 tile and automatic 209 personnel events removed; 201 events retained.")

for folder in ["BusinessLayer/dt209", "KnowledgeSystem/Views/02_StandardsAndTechs/09_ISO14001Docs"]:
    for path in (ROOT / folder).glob("*.cs"):
        assert not any(name in path.read_text(encoding="utf-8-sig") for name in ["dt209_UpdateUsrReq", "dt209_ReqUpdateDocs", "uc209_UpdateUsrReq", "f209_UpdateUsrReq"]), path
print("PASS: removed personnel feature has no remaining runtime references.")
