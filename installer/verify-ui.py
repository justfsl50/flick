"""Verify the built MSI contains the full branded wizard UI, license agreement, and launch option."""
import ctypes as c
from pathlib import Path

BASE = Path(__file__).resolve().parent.parent
VERSION = (BASE / "VERSION").read_text(encoding="utf-8").strip()
MSI_PATH = BASE / "bin" / f"Flick-{VERSION}-x64.msi"

msi = c.WinDLL("msi")
db = c.c_uint()


def check(rc, ctx=""):
    if rc:
        raise RuntimeError(f"MSI error {rc}: {ctx}")


def col(sql):
    view, row = c.c_uint(), c.c_uint()
    check(msi.MsiDatabaseOpenViewW(db, sql, c.byref(view)), sql)
    check(msi.MsiViewExecute(view, 0), sql)
    out = []
    try:
        while True:
            rc = msi.MsiViewFetch(view, c.byref(row))
            if rc == 259:  # ERROR_NO_MORE_ITEMS
                break
            check(rc, sql)
            sz = c.c_uint(512)
            buf = c.create_unicode_buffer(sz.value)
            check(msi.MsiRecordGetStringW(row, 1, buf, c.byref(sz)), sql)
            out.append(buf.value)
            msi.MsiCloseHandle(row)
            row = c.c_uint()
    finally:
        if row.value:
            msi.MsiCloseHandle(row)
        if view.value:
            msi.MsiCloseHandle(view)
    return out


check(msi.MsiOpenDatabaseW(str(MSI_PATH), None, c.byref(db)), str(MSI_PATH))
try:
    dialogs = set(col("SELECT `Dialog` FROM `Dialog`"))
    for req in (
        "WelcomeDlg",
        "LicenseAgreementDlg",
        "CustomizeDlg",
        "ProgressDlg",
        "ExitDialog",
        "MaintenanceWelcomeDlg",
        "MaintenanceTypeDlg",
    ):
        assert req in dialogs, f"Missing dialog {req}; found {sorted(dialogs)}"
    assert len(dialogs) >= 10, f"Too few dialogs: {sorted(dialogs)}"

    actions = set(col("SELECT `Action` FROM `CustomAction`"))
    assert "LaunchFlick" in actions, f"Missing LaunchFlick custom action; found {sorted(actions)}"

    icons = set(col("SELECT `Name` FROM `Icon`"))
    assert "FlickIcon" in icons, f"Missing FlickIcon; found {sorted(icons)}"

    props = set(col("SELECT `Property` FROM `Property`"))
    for req in (
        "ARPPRODUCTICON",
        "ARPURLINFOABOUT",
        "ARPHELPLINK",
        "WIXUI_EXITDIALOGOPTIONALCHECKBOX",
        "WIXUI_EXITDIALOGOPTIONALCHECKBOXTEXT",
    ):
        assert req in props, f"Missing property {req}"

    def rows(sql, ncols):
        view, row = c.c_uint(), c.c_uint()
        check(msi.MsiDatabaseOpenViewW(db, sql, c.byref(view)), sql)
        check(msi.MsiViewExecute(view, 0), sql)
        out = []
        try:
            while True:
                rc = msi.MsiViewFetch(view, c.byref(row))
                if rc == 259:
                    break
                check(rc, sql)
                vals = []
                for idx in range(1, ncols + 1):
                    sz = c.c_uint(512)
                    buf = c.create_unicode_buffer(sz.value)
                    check(msi.MsiRecordGetStringW(row, idx, buf, c.byref(sz)), sql)
                    vals.append(buf.value)
                out.append(tuple(vals))
                msi.MsiCloseHandle(row)
                row = c.c_uint()
        finally:
            if row.value:
                msi.MsiCloseHandle(row)
            if view.value:
                msi.MsiCloseHandle(view)
        return out

    ca_rows = rows(
        "SELECT `Action`, `Type`, `Source`, `Target` FROM `CustomAction` WHERE `Action`='LaunchFlick'", 4
    )
    assert ca_rows and ca_rows[0][2] == "FlickExe" and "--setup" in ca_rows[0][3], f"Unexpected LaunchFlick CA: {ca_rows}"

    finish_events = rows(
        "SELECT `Event`, `Argument`, `Condition`, `Ordering` FROM `ControlEvent` "
        "WHERE `Dialog_`='ExitDialog' AND `Control_`='Finish' ORDER BY `Ordering`", 4
    )
    assert any(ev == "DoAction" and arg == "LaunchFlick" for ev, arg, _, _ in finish_events), (
        f"LaunchFlick not wired to ExitDialog Finish: {finish_events}"
    )

    lic_ctl = col(
        "SELECT `Control` FROM `Control` WHERE `Dialog_`='LicenseAgreementDlg' AND `Property`='LicenseAccepted'"
    )
    assert lic_ctl, "Missing license acceptance checkbox on LicenseAgreementDlg"

    launch_ctl = col(
        "SELECT `Control` FROM `Control` WHERE `Dialog_`='ExitDialog' AND `Property`='WIXUI_EXITDIALOGOPTIONALCHECKBOX'"
    )
    assert launch_ctl, "Missing launch checkbox on ExitDialog"

    features = set(col("SELECT `Feature` FROM `Feature`"))
    for req in ("MainFeature", "DesktopShortcutFeature", "StartupFeature"):
        assert req in features, f"Missing feature {req}; found {sorted(features)}"

    print(
        f"MSI UI verified: {len(dialogs)} dialogs, features={sorted(features)}, "
        f"license={lic_ctl}, launch={launch_ctl}, ca={ca_rows[0]}, finish_events={finish_events}"
    )
finally:
    if db.value:
        msi.MsiCloseHandle(db)
