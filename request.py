import http.client,ssl,sys
ctx=ssl.SSLContext(ssl.PROTOCOL_TLS_CLIENT)
ctx.load_verify_locations(cafile='test.pem')
conn=http.client.HTTPSConnection(sys.argv[1],5053,context=ctx,timeout=10)
conn.request('POST','/pair',sys.argv[2],{'Origin':'https://wangcanhao-cmd.github.io','Content-Type':'text/plain'})
res=conn.getresponse()
assert res.status==200
print(res.read().decode())
conn.close()
