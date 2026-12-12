"""End-to-end HTTP checks; creates and deletes only its own records. Run with the local server up."""
import urllib.request as req, urllib.parse as url, urllib.error, http.cookiejar, re, json, os, uuid
base=os.environ.get('CATAN_TEST_URL','http://127.0.0.1:8080')
jar=http.cookiejar.CookieJar()
client=req.build_opener(req.HTTPCookieProcessor(jar))
count=0
def request(path,data=None):
 try:
  r=client.open(req.Request(base+path,data=None if data is None else url.urlencode(data).encode()),timeout=15)
 except urllib.error.HTTPError as e:r=e
 return r.status,r.read().decode('utf-8'),r.url
def check(name,value):
 global count
 assert value,name
 count+=1
 print('PASS',name)
def csrf(html):return re.search(r'name="csrf" value="([A-F0-9]+)"',html).group(1)
for path in ['/','/rules','/resources','/journal','/rooms','/login','/article?slug=trading']:
 s,b,_=request(path);check('GET '+path,s==200 and '{{' not in b)
s,b,_=request('/contact');check('Removed feedback page returns 404',s==404)
s,b,_=request('/missing');check('Unknown route 404',s==404)
s,b,u=request('/admin');check('Admin requires login',u.endswith('/login'))
s,b,_=request('/rooms',{'name':'No CSRF'});check('CSRF denied',s==403)
_,b,_=request('/login');token=csrf(b)
s,b,_=request('/login',{'csrf':token,'login':'admin','password':'wrong'});check('Wrong password rejected',s==401)
s,b,u=request('/login',{'csrf':token,'login':'admin','password':os.environ['CATAN_ADMIN_PASSWORD']});check('Admin login',s==200 and '/admin' in u and 'Капитанская' in b)
token=csrf(b)
models={
 'articles':{'Title':'HTTP test <script>','Slug':'http-'+uuid.uuid4().hex,'Category':'Test','Summary':'Short test summary','Body':'Plain <script>alert(1)</script>','Published':'true'},
 'resources':{'Name':'Test resource','Terrain':'Test','Description':'Test description','Details':'Full resource details','Icon':'wood','Hex':'forest','HexDetails':'Test forest tile'},
 'rooms':{'Name':'Test room','Host':'Test Captain','Description':'Test description','Capacity':'6','Status':'Набор игроков'}}
for kind,data in models.items():
 s,b,_=request('/admin/save',dict(data,csrf=token,kind=kind,id=0));check(kind+' create',s==200 and 'Изменения сохранены' in b)
 record=re.search(r'/admin/edit\?kind='+kind+r'&id=(\d+)',b).group(1)
 try:
  s,b,_=request('/admin/edit?kind='+kind+'&id='+record);check(kind+' editor render',s==200 and '{{' not in b)
  if kind=='articles':check('XSS encoded', '&lt;script&gt;' in b and '<script>alert' not in b)
  key='Title' if kind=='articles' else 'Name';data[key]='Updated test record'
  s,b,_=request('/admin/save',dict(data,csrf=token,kind=kind,id=record));check(kind+' update',s==200 and 'Updated test record' in b)
 finally:
  s,b,_=request('/admin/delete',{'csrf':token,'kind':kind,'id':record});check(kind+' delete',s==200 and 'Updated test record' not in b)
 s,b,_=request('/admin/edit?kind='+kind+'&id='+record);check(kind+' deleted absent',s==404)
s,b,_=request('/rooms',{'csrf':token,'name':'bad','host':'<script>','capacity':'99'});check('Server room validation',s==422)
s,b,_=request('/api/rooms');check('AJAX JSON response',s==200 and isinstance(json.loads(b),list))
s,b,_=request('/rooms',{'csrf':token,'name':'Smoke room','host':'Test Captain','capacity':'5','description':'Disposable test'});check('Public room form',s==503 and 'Онлайн-игра' in b)
_,rooms,_=request('/api/rooms');rid=next(r['Id'] for r in json.loads(rooms) if r['Name']=='Smoke room');request('/admin/delete',{'csrf':token,'kind':'rooms','id':rid})
s,b,_=request('/admin/save',{'csrf':token,'kind':'invalid','id':'-1'});check('Malformed request handled',s==400)
s,b,_=request('/logout',{'csrf':token});check('Logout',s==200)
s,b,u=request('/admin');check('Logged out admin inaccessible',u.endswith('/login'))
s,b,_=request('/');check('Server survives invalid requests',s==200)
print(f'Result: {count} checks passed')

