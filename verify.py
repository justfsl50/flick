"""Inspect the MSI cabinet without installing, then compare each file."""
import ctypes as c
from pathlib import Path
import tempfile, subprocess
base=Path(__file__).resolve().parent
version=(base/'VERSION').read_text().strip()
msi=c.WinDLL('msi')
db,view,row=c.c_uint(),c.c_uint(),c.c_uint()
def check(code):
    if code: raise c.WinError(code)
try:
    check(msi.MsiOpenDatabaseW(str(base/'bin'/('Flick-'+version+'-x64.msi')),None,c.byref(db)))
    query="SELECT "+chr(96)+"Data"+chr(96)+" FROM _Streams WHERE Name='Flick.cab'"
    check(msi.MsiDatabaseOpenViewW(db,query,c.byref(view)))
    check(msi.MsiViewExecute(view,0))
    check(msi.MsiViewFetch(view,c.byref(row)))
    length=c.c_uint(msi.MsiRecordDataSize(row,1))
    data=c.create_string_buffer(length.value)
    check(msi.MsiRecordReadStream(row,1,data,c.byref(length)))
    with tempfile.TemporaryDirectory(dir=base/'bin') as tmp:
        folder=Path(tmp)
        cab=folder/'data.cab'
        cab.write_bytes(data.raw)
        subprocess.run(['expand.exe',str(cab),'-F:*',tmp],check=True)
        for cab_id,name,path in [('FlickExe','Flick.exe','bin/Flick.exe'),('GuideMd','Guide.md','Guide12.md'),('LicenseTxt','License.txt','LICENSE')]:
            extracted=folder/cab_id if (folder/cab_id).exists() else folder/name
            assert extracted.read_bytes()==(base/path).read_bytes(),name
        print('All embedded files match.')
finally:
    for h in (row,view,db):
        if h.value: msi.MsiCloseHandle(h)
