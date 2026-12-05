# curlreview/geminabox:1 - geminabox 4.1.1 (compact index with RFC 9530 Repr-Digest, also on 206 ranges).
FROM ruby:3.4.13-alpine3.24
# Every gem pinned (versions resolved on 2026-12-02); dependencies first so geminabox does not pull newer ones.
RUN gem install --no-document rack:3.2.9 rack-protection:4.2.2 rack-session:2.1.2 mustermann:3.1.1 tilt:2.10.0 sinatra:4.2.2 \
      builder:3.3.0 httpclient:2.11.0 nesty:1.0.2 faraday-net_http:3.5.0 faraday:2.15.1 reentrant_flock:0.1.1 \
      compact_index:0.15.0 rubygems-generate_index:1.2.0 rss:0.3.1 rexml:3.4.4 webrick:1.9.2 rackup:2.3.1 \
 && gem install --no-document geminabox:4.1.1
WORKDIR /fixture
COPY digesttest.gemspec ./
# Five versions so /info/digesttest is well over 100 bytes (a -r 0-99 range is a real partial).
RUN mkdir lib && echo 'module Digesttest; end' > lib/digesttest.rb \
 && for v in 1.0.0 1.0.1 1.1.0 1.2.0 2.0.0; do VERSION=$v gem build -q digesttest.gemspec; done && ls *.gem
COPY config.ru /app/config.ru
COPY preload.sh /preload.sh
RUN sh /preload.sh
EXPOSE 9292
WORKDIR /app
CMD ["rackup", "-s", "webrick", "-o", "0.0.0.0", "-p", "9292", "/app/config.ru"]
