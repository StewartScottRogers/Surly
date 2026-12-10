# Tiny throw-away gem preloaded into geminabox so /info/digesttest has content. VERSION comes from the env.
Gem::Specification.new do |s|
  s.name = "digesttest"
  s.version = ENV.fetch("VERSION")
  s.summary = "curlreview Repr-Digest fixture"
  s.authors = ["curlreview"]
  s.license = "MIT"
  s.files = ["lib/digesttest.rb"]
  s.add_dependency "rake", ">= 12.0"
end
