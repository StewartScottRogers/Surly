# curlreview/h2-negative:1 - gRPC's scripted HTTP/2 misbehaviour server (test/http2_test, Twisted + hyper-h2), h2c only.
# Upstream is Python-2 era code (dict.has_key, str buffers); the RUN below patches it minimally for Python 3.12.
# One test case per port, in sorted order from 8080:
#   8080 data_frame_padding  8081 goaway  8082 max_streams  8083 no_df_padding_sanity_test
#   8084 ping  8085 rst_after_data  8086 rst_after_header  8087 rst_during_data
FROM python:3.12.16-slim
ARG GRPC_SHA=4d052614c1fdd60815db6ce6dc7d63ec391c0988
# h2 2.6.1 is the version gRPC's own interop Dockerfile pins; newer h2 dropped H2Connection(client_side=...).
# protobuf 3.20.3 still loads the old-style generated messages_pb2.py (pure-Python implementation).
ENV PROTOCOL_BUFFERS_PYTHON_IMPLEMENTATION=python PYTHONUNBUFFERED=1
COPY sitecustomize.py /usr/local/lib/python3.12/site-packages/sitecustomize.py
RUN pip install --no-cache-dir twisted==24.11.0 h2==2.6.1 hpack==2.3.0 hyperframe==5.2.0 protobuf==3.20.3 \
      attrs==26.1.0 automat==25.4.16 constantly==23.10.4 hyperlink==21.0.0 idna==3.20 incremental==24.11.0 \
      packaging==26.4 typing-extensions==4.16.0 zope-interface==8.7 \
 && mkdir /srv/h2 && cd /srv/h2 \
 && for f in http2_base_server.py http2_test_server.py messages_pb2.py test_data_frame_padding.py test_goaway.py \
      test_max_streams.py test_ping.py test_rst_after_data.py test_rst_after_header.py test_rst_during_data.py; do \
      python -c "import urllib.request,sys; urllib.request.urlretrieve(sys.argv[1], sys.argv[2])" \
        "https://raw.githubusercontent.com/grpc/grpc/${GRPC_SHA}/test/http2_test/$f" "$f"; done \
 && sed -i -E 's/self\._handlers\.has_key\(("[A-Za-z]+")\)/\1 in self._handlers/; s/self\._send_remaining\.has_key\(stream_id\)/stream_id in self._send_remaining/; s/self\._recv_buffer\[event\.stream_id\] = ""/self._recv_buffer[event.stream_id] = b""/' http2_base_server.py \
 && sed -i -E 's/_TEST_CASE_MAPPING\.has_key\(self\._testcase\)/self._testcase in _TEST_CASE_MAPPING/' http2_test_server.py \
 && sed -i 's|response_len / 2|response_len // 2|' test_rst_during_data.py \
 && ! grep -n 'has_key' *.py \
 && ! grep -nE '[a-z_)] / [a-z0-9_(]' test_*.py http2_*.py \
 && python -c "import http2_test_server"
# gRPC-framed SimpleRequest{response_size: 10}; copy it out with `docker cp <name>:/srv/h2/grpc-request.bin .`
RUN printf '\000\000\000\000\002\020\012' > /srv/h2/grpc-request.bin
WORKDIR /srv/h2
EXPOSE 8080-8087
CMD ["python", "http2_test_server.py", "--base_port", "8080"]
