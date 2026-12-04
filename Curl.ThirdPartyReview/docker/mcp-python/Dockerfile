# MCP Python SDK v2.3.0 example servers: everything-server (conformance) and simple-auth (OAuth AS + RS).
FROM python:3.12.16-slim
ADD https://github.com/modelcontextprotocol/python-sdk/archive/refs/tags/v2.3.0.tar.gz /src/sdk.tgz
RUN cd /src && tar xzf sdk.tgz && rm sdk.tgz \
 && E=/src/python-sdk-2.3.0/examples/servers \
 # The examples bind to "localhost" only: listen on all interfaces, keep the advertised URLs.
 && sed -i 's/mcp_server.run(transport=transport, host=host, port=port)/mcp_server.run(transport=transport, host="0.0.0.0", port=port)/' $E/simple-auth/mcp_simple_auth/server.py \
 && sed -i 's/host=server_settings.host,/host="0.0.0.0",/' $E/simple-auth/mcp_simple_auth/auth_server.py \
 && sed -i 's/transport="streamable-http",$/transport="streamable-http", host="0.0.0.0",/' $E/everything-server/mcp_everything_server/server.py \
 && grep -q 'host="0.0.0.0", port=port)' $E/simple-auth/mcp_simple_auth/server.py \
 && grep -q 'host="0.0.0.0",' $E/simple-auth/mcp_simple_auth/auth_server.py \
 && grep -q 'transport="streamable-http", host="0.0.0.0",' $E/everything-server/mcp_everything_server/server.py \
 && pip install --no-cache-dir mcp==2.3.0 $E/everything-server $E/simple-auth
COPY entrypoint.sh /entrypoint.sh
RUN chmod 755 /entrypoint.sh
ENTRYPOINT ["/entrypoint.sh"]
