import base64,io,json,os,sys,urllib.request,zipfile
o=os.path.join(os.environ['RUNNER_TEMP'],'out'); b=io.BytesIO()
with zipfile.ZipFile(b,'w',zipfile.ZIP_DEFLATED) as z:
    for f in os.listdir(o): z.write(os.path.join(o,f),f)
r=urllib.request.Request(f"https://api.github.com/repos/{os.environ['GITHUB_REPOSITORY']}/git/blobs",json.dumps({'content':base64.b64encode(b.getvalue()).decode(),'encoding':'base64'}).encode(),{'Authorization':'Bearer '+os.environ['TOKEN'],'Accept':'application/vnd.github+json'})
print('::notice::BLOB '+sys.argv[1]+' '+json.load(urllib.request.urlopen(r))['sha'])
