import zipfile, subprocess, os
from pathlib import Path
from tempfile import TemporaryDirectory
root=Path(__file__).resolve().parent.parent
with TemporaryDirectory() as d:
    pack=Path(d)/'shaders.zip'
    with zipfile.ZipFile(pack,'w',zipfile.ZIP_DEFLATED) as z:
        for f in sorted((root/'shader-replace').rglob('*')):
            if f.is_file(): z.write(f,f.relative_to(root))
    assert sum(n.endswith('.dxil') for n in z.namelist())==111
    subprocess.run([os.environ['WINDIR']+r'\Microsoft.NET\Framework64\v4.0.30319\csc.exe','/target:winexe','/platform:x64','/optimize+','/r:System.Web.Extensions.dll','/r:System.Windows.Forms.dll','/r:System.IO.Compression.dll','/resource:'+str(pack)+',shaders.zip','/win32icon:LarpNaiki.ico','/out:StartLarpNaiki.exe',r'source\StartLarpNaiki.cs',r'source\AutoUpdate.cs'],cwd=root,check=True)
