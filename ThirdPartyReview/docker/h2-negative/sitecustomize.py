# h2 2.6.1 (and its hpack/hyperframe) use collections.MutableMapping etc., removed in Python 3.10.
import collections
import collections.abc

for _n in ("MutableMapping", "Mapping", "MutableSet", "Iterable", "Callable", "Sequence"):
    setattr(collections, _n, getattr(collections.abc, _n))
