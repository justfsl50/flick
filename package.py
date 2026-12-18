"""Build per-user x64 MSI with Windows Python 3.12, after build.cmd."""
import msilib as m
from msilib import schema, sequence
from pathlib import Path
from uuid import NAMESPACE_URL, uuid5
import os
os.chdir(Path(__file__).resolve().parent)
version = Path('VERSION').read_text().strip()
assert m.AMD64 and version.count('.') == 2
name = 'bin/Flick-'+version+'-x64.msi'
upgrade = '{A8D771E5-36AA-4F0F-9C81-49DB8433F0F8}'
product = '{'+str(uuid5(NAMESPACE_URL,'https://github.com/justfsl50/flick/'+version))+'}'
db = m.init_database(name,schema,'Flick',product,version,'Flick contributors')
si = db.GetSummaryInformation(3)
si.SetProperty(m.PID_WORDCOUNT,10)
si.SetProperty(m.PID_PAGECOUNT,500)
si.Persist()
m.add_data(db,'Property',[('UpgradeCode',upgrade),('ARPNOMODIFY','1'),('LIMITUI','1'),
    ('SecureCustomProperties','OLDVERSION'),('ARPURLINFOABOUT','https://github.com/justfsl50/flick')])
m.add_data(db,'Upgrade',[(upgrade,None,version,None,0,None,'OLDVERSION')])
m.add_data(db,'AdminExecuteSequence',sequence.AdminExecuteSequence)
m.add_data(db,'AdminUISequence',[row for row in sequence.AdminUISequence if row[2]>0])
m.add_data(db,'InstallExecuteSequence',sequence.InstallExecuteSequence)
m.add_data(db,'InstallUISequence',[row for row in sequence.InstallUISequence if row[2]>0])
m.add_data(db,'Directory',[('TARGETDIR',None,'SourceDir'),('LocalAppDataFolder','TARGETDIR','.'),
    ('UserPrograms','LocalAppDataFolder','Programs'),('INSTALLDIR','UserPrograms','Flick'),
    ('ProgramMenuFolder','TARGETDIR','.')])
m.Feature(db,'Main','Flick','Mouse gestures',1)
m.add_data(db,'Component',[('App','{053ECC08-B965-4EDB-AE0E-C34BB29077A8}','INSTALLDIR',260,None,'Installed')])
m.add_data(db,'FeatureComponents',[('Main','App')])
m.add_data(db,'Registry',[('Installed',1,r'Software\Flick','InstalledVersion',version,'App')])
m.add_data(db,'Shortcut',[('StartFlick','ProgramMenuFolder','Flick','App','[INSTALLDIR]Flick.exe',None,'Flick gestures',None,None,None,1,'INSTALLDIR')])
cab=m.CAB('Flick.cab')
for file,path in [('Flick.exe','bin/Flick.exe'),('Guide.md','Guide12.md'),('License.txt','LICENSE')]:
    idx,key=cab.append(str(Path(path).resolve()),file,None)
    m.add_data(db,'File',[(key,'App',file,Path(path).stat().st_size,version+'.0' if idx==1 else None,None,512,idx)])
cab.commit(db)
db.Commit()
for table,count in [('File',3),('CustomAction',0),('Shortcut',1),('Media',1)]:
    view=db.OpenView('SELECT * FROM '+chr(96)+table+chr(96))
    view.Execute(None)
    assert len(list(iter(view.Fetch,None)))==count
    view.Close()
print(name,'verified')

