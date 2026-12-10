#!/bin/sh
# Writes a 3 s, 8000 Hz, 16-bit, mono PCM WAV file (444 Hz square wave) with perl-base (no audio tools needed).
exec perl -e '
  my ($rate, $secs) = (8000, 3);
  my $n = $rate * $secs;
  my $data = join "", map { pack("s<", (int($_ / 9) % 2) ? -8192 : 8192) } 0 .. $n - 1;
  open my $f, ">", $ARGV[0] or die $!; binmode $f;
  print $f "RIFF", pack("V", 36 + length $data), "WAVEfmt ",
           pack("VvvVVvv", 16, 1, 1, $rate, $rate * 2, 2, 16), "data", pack("V", length $data), $data;
' "$1"
