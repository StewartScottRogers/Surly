"""Make impacket 0.13.1 smbserver check passwords on SMB1 *standard security* session setups.

Stock impacket grants access to any user/password on that path ("Do the verification here, for just now we grant
access"). curl's SMB client uses exactly that path (24-byte LM + NT responses), so without this patch a wrong
password still succeeds. With credentials configured (-username/-password), the NT response must equal
DES(NT hash, server challenge) (NTLMv1) or be a valid NTLMv2 response; otherwise STATUS_LOGON_FAILURE.
"""
import sys

path = sys.argv[1]
src = open(path, encoding='utf-8').read()
old = r"""            # Do the verification here, for just now we grant access
            # TODO: Manage more UIDs for the same session
            errorCode = STATUS_SUCCESS
            connData['Uid'] = 10
            connData['Authenticated'] = True
"""
new = r"""            # curlreview patch: verify NTLMv1 / NTLMv2 responses against the configured credentials.
            errorCode = STATUS_SUCCESS
            if len(smbServer.getCredentials()) > 0:
                errorCode = STATUS_LOGON_FAILURE
                identity = sessionSetupData['Account']
                if isinstance(identity, bytes):
                    identity = identity.decode('utf-16le' if recvPacket['Flags2'] & smb.SMB.FLAGS2_UNICODE
                                               else 'latin-1', 'replace')
                identity = identity.rstrip('\x00').lower()
                if identity in smbServer.getCredentials():
                    _uid, _lm, _nt = smbServer.getCredentials()[identity]
                    if len(_nt) == 32:
                        _nt = unhexlify(_nt)
                    _chal = connData.get('EncryptionKey', b'\x11\x22\x33\x44\x55\x66\x77\x88')
                    _resp = sessionSetupData['UnicodePwd']
                    if len(_resp) == 24:
                        if ntlm.ntlmssp_DES_encrypt(_nt, _chal) == _resp:
                            errorCode = STATUS_SUCCESS
                    elif len(_resp) > 24:
                        _dom = sessionSetupData['PrimaryDomain']
                        if isinstance(_dom, bytes):
                            _dom = _dom.decode('utf-16le' if recvPacket['Flags2'] & smb.SMB.FLAGS2_UNICODE
                                               else 'latin-1', 'replace')
                        _key = ntlm.hmac_md5(_nt, (identity.upper() + _dom.rstrip('\x00')).encode('utf-16le'))
                        if ntlm.hmac_md5(_key, _chal + _resp[16:]) == _resp[:16]:
                            errorCode = STATUS_SUCCESS
            connData['Uid'] = 10
            connData['Authenticated'] = errorCode == STATUS_SUCCESS
            if errorCode != STATUS_SUCCESS:
                smbServer.log('User %s rejected (basic): bad user or password' % sessionSetupData['Account'])
"""
assert src.count(old) == 1, 'impacket source changed; patch does not apply'
src = src.replace(old, new)
if 'from binascii import unhexlify' not in src:
    src = src.replace('\nimport ', '\nfrom binascii import unhexlify\nimport ', 1)
open(path, 'w', encoding='utf-8').write(src)
print('patched', path)
