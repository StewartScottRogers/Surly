# curlreview/tftpd:1

tftp-hpa (alpine 3.20) serving `/srv/tftp`: `hello.txt` ("hello from tftpd") and `big.bin` (100000 random bytes,
196 blocks at 512). Uploads allowed (`-c` creates new files). Data ports limited by env `PORT_RANGE` (default 6900:6909).

Build: `docker build -t curlreview/tftpd:1 .`

Run: `docker run -d --name tftpd --network <net> curlreview/tftpd:1`

Smoke (client container on the same docker network):

    curl tftp://tftpd/hello.txt                    -> hello from tftpd
    curl tftp://tftpd/big.bin | md5sum             -> same md5 as /srv/tftp/big.bin in the container
    curl -T f tftp://tftpd/up.txt                  -> exit 0
    curl --tftp-blksize 1024 tftp://tftpd/up.txt   -> file content

LIMITATION: from the Windows host through Docker Desktop published UDP ports (`-p 127.0.0.1:<P>:69/udp`) it does NOT
work (curl exit 28, timeout). TFTP replies come from a new ephemeral port, which the Docker Desktop UDP proxy does not
route back, even with the data range pinned (`-e PORT_RANGE=a:b` and that range published). Run the client inside a
container on the same docker network (Linux build of the port), or keep the Python TFTP server for Windows-host tests.
