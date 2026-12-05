require "geminabox"
Geminabox.data = "/data"
Geminabox.rubygems_proxy = false
Geminabox.allow_remote_failure = true
run Geminabox::Server
