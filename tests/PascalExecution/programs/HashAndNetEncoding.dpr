program HashAndNetEncoding;
{ System.Hash and System.NetEncoding (TO-DO-PAS "Native Pascal: System.Hash and System.NetEncoding") against their
  standards' test vectors: MD5's (RFC 1321), SHA-1's and SHA-2's (FIPS 180-4's examples, one and two blocks, a million
  a's given in pieces), HMAC's (RFC 2202 and RFC 4231, a key longer than a block among them), Bob Jenkins' lookup3's
  own; incremental updates, a finished hash, streams and a file; Base64's (RFC 4648), in MIME's lines, in one line and
  for URLs, and URL and HTML encoding. }
uses
  System.SysUtils, System.Classes, System.IOUtils, System.Hash, System.NetEncoding;

procedure Hashes;
const
  Two = 'abcdbcdecdefdefgefghfghighijhijkijkljklmklmnlmnomnopnopq';
  Four = 'abcdefghbcdefghicdefghijdefghijkefghijklfghijklmghijklmnhijklmnoijklmnopjklmnopqklmnopqrlmnopqrsmnopqrstnopqrstu';
var
  MD5: THashMD5;
  SHA1: THashSHA1;
  SHA2: THashSHA2;
  Piece: string;
  I: Integer;
begin
  WriteLn('-- MD5');
  WriteLn(THashMD5.GetHashString(''));
  WriteLn(THashMD5.GetHashString('a'));
  WriteLn(THashMD5.GetHashString('abc'));
  WriteLn(THashMD5.GetHashString('message digest'));
  WriteLn(THashMD5.GetHashString('abcdefghijklmnopqrstuvwxyz'));
  WriteLn(THashMD5.GetHashString('ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789'));
  WriteLn(THashMD5.GetHashString('12345678901234567890123456789012345678901234567890123456789012345678901234567890'));
  WriteLn('-- SHA-1');
  WriteLn(THashSHA1.GetHashString(''));
  WriteLn(THashSHA1.GetHashString('abc'));
  WriteLn(THashSHA1.GetHashString(Two));
  WriteLn('-- SHA-2');
  WriteLn(THashSHA2.GetHashString('abc', THashSHA2.TSHA2Version.SHA224));
  WriteLn(THashSHA2.GetHashString(Two, THashSHA2.TSHA2Version.SHA224));
  WriteLn(THashSHA2.GetHashString(''));
  WriteLn(THashSHA2.GetHashString('abc'));
  WriteLn(THashSHA2.GetHashString(Two));
  WriteLn(THashSHA2.GetHashString('abc', THashSHA2.TSHA2Version.SHA384));
  WriteLn(THashSHA2.GetHashString(Four, THashSHA2.TSHA2Version.SHA384));
  WriteLn(THashSHA2.GetHashString('abc', THashSHA2.TSHA2Version.SHA512));
  WriteLn(THashSHA2.GetHashString(Four, THashSHA2.TSHA2Version.SHA512));
  WriteLn(THashSHA2.GetHashString('abc', THashSHA2.TSHA2Version.SHA512_224));
  WriteLn(THashSHA2.GetHashString('abc', THashSHA2.TSHA2Version.SHA512_256));
  WriteLn('-- a million a''s');
  Piece := StringOfChar('a', 1000);
  MD5 := THashMD5.Create;
  SHA1 := THashSHA1.Create;
  SHA2 := THashSHA2.Create;
  for I := 1 to 1000 do
  begin
    MD5.Update(Piece);
    SHA1.Update(Piece);
    SHA2.Update(Piece);
  end;
  WriteLn(MD5.HashAsString);
  WriteLn(SHA1.HashAsString);
  WriteLn(SHA2.HashAsString);
  WriteLn('-- updates');
  SHA2 := THashSHA2.Create(THashSHA2.TSHA2Version.SHA512);
  for I := 1 to Length(Four) do
    SHA2.Update(Four[I]);
  WriteLn(SHA2.HashAsString = THashSHA2.GetHashString(Four, THashSHA2.TSHA2Version.SHA512), ' ', SHA2.HashAsString = SHA2.HashAsString,
    ' ', SHA2.GetHashSize, ' ', SHA2.GetBlockSize, ' ', MD5.GetHashSize, ' ', SHA1.GetHashSize, ' ', MD5.GetBlockSize);
  try
    SHA2.Update('more');
  except
    on E: Exception do
      WriteLn(E.ClassName, ': ', E.Message);
  end;
  SHA1 := THashSHA1.Create;
  SHA1.Update('abc');
  SHA1.Update(Four + Two);
  WriteLn(SHA1.HashAsString = THashSHA1.GetHashString('abc' + Four + Two));
  SHA2.Reset;
  SHA2.Update(TBytes.Create(97, 98, 99, 100), 3);
  WriteLn(SHA2.HashAsString = THashSHA2.GetHashString('abc', THashSHA2.TSHA2Version.SHA512));
  MD5 := THashMD5.Create;
  MD5.Update(Piece[1], 0);
  WriteLn(MD5.HashAsString, ' ', Length(MD5.HashAsBytes), ' ', THashMD5.GetHashString('é') = THash.DigestAsString(THashMD5.GetHashBytes('é')));
  WriteLn(THash.DigestAsStringGUID(THashMD5.GetHashBytes('abc')), ' ', IntToHex(THash.ToBigEndian(Cardinal($01020304)), 8), ' ',
    IntToHex(THash.DigestAsInteger(TBytes.Create($12, $34, $56, $78)), 8));
end;

procedure HMACs;
var
  Key: TBytes;
  I: Integer;
begin
  WriteLn('-- HMAC');
  SetLength(Key, 16);
  for I := 0 to 15 do
    Key[I] := $0B;
  WriteLn(THash.DigestAsString(THashMD5.GetHMACAsBytes('Hi There', Key)));
  WriteLn(THashMD5.GetHMAC('what do ya want for nothing?', 'Jefe'));
  WriteLn(THashSHA1.GetHMAC('what do ya want for nothing?', 'Jefe'));
  WriteLn(THashSHA2.GetHMAC('what do ya want for nothing?', 'Jefe', THashSHA2.TSHA2Version.SHA224));
  WriteLn(THashSHA2.GetHMAC('what do ya want for nothing?', 'Jefe'));
  WriteLn(THashSHA2.GetHMAC('what do ya want for nothing?', 'Jefe', THashSHA2.TSHA2Version.SHA384));
  WriteLn(THashSHA2.GetHMAC('what do ya want for nothing?', 'Jefe', THashSHA2.TSHA2Version.SHA512));
  SetLength(Key, 131);
  for I := 0 to 130 do
    Key[I] := $AA;
  WriteLn(THash.DigestAsString(THashSHA2.GetHMACAsBytes('Test Using Larger Than Block-Size Key - Hash Key First', Key)));
end;

procedure BobJenkins;
var
  Text: AnsiString;
  Hash: THashBobJenkins;
  Empty: Byte;
  Wide: string;
begin
  WriteLn('-- Bob Jenkins');
  Wide := 'ab';
  Empty := 0;
  Text := 'Four score and seven years ago';
  WriteLn(IntToHex(THashBobJenkins.GetHashValue(Empty, 0, 0), 8), ' ', IntToHex(THashBobJenkins.GetHashValue(Empty, 0, Integer($DEADBEEF)), 8),
    ' ', IntToHex(THashBobJenkins.GetHashValue(Text[1], 30, 0), 8), ' ', IntToHex(THashBobJenkins.GetHashValue(Text[1], 30, 1), 8));
  Hash := THashBobJenkins.Create;
  Hash.Update(Text[1], 30);
  WriteLn(Hash.HashAsString, ' ', IntToHex(Hash.HashAsInteger, 8), ' ', Length(Hash.HashAsBytes));
  Hash.Reset(1);
  Hash.Update(Text[1], 30);
  WriteLn(Hash.HashAsString, ' ', THashBobJenkins.GetHashString('Four score and seven years ago'), ' ',
    THashBobJenkins.GetHashValue(Wide) = THashBobJenkins.GetHashValue(Wide[1], 4, 0));
end;

procedure StreamsAndFiles;
var
  Stream: TBytesStream;
  Name: string;
begin
  WriteLn('-- streams and files');
  Stream := TBytesStream.Create(TEncoding.UTF8.GetBytes('abc'));
  try
    WriteLn(THashSHA1.GetHashString(Stream));
    Stream.Position := 1;
    WriteLn(THashMD5.GetHashString(Stream) = THashMD5.GetHashString('bc'));
  finally
    Stream.Free;
  end;
  Name := TPath.Combine(TPath.GetTempPath, 'npas-hash-' + TPath.GetRandomFileName);
  TFile.WriteAllText(Name, 'abc');
  try
    WriteLn(THashSHA2.GetHashStringFromFile(Name));
    WriteLn(THashMD5.GetHashStringFromFile(Name), ' ', Length(THashSHA1.GetHashBytesFromFile(Name)));
  finally
    TFile.Delete(Name);
  end;
end;

procedure Encodings;
var
  S, Long: string;
  I: Integer;
  Input, Output: TStringStream;
begin
  WriteLn('-- Base64');
  for S in ['', 'f', 'fo', 'foo', 'foob', 'fooba', 'foobar'] do
    Write('[', TNetEncoding.Base64.Encode(S), ']');
  WriteLn;
  for S in ['', 'Zg==', 'Zm8=', 'Zm9v', 'Zm9vYg==', 'Zm9vYmE=', 'Zm9vYmFy', 'Zm9v' + #13#10 + 'YmFy'] do
    Write('[', TNetEncoding.Base64.Decode(S), ']');
  WriteLn;
  Long := '';
  for I := 1 to 60 do
    Long := Long + Char(Ord('a') + I mod 26);
  WriteLn(TNetEncoding.Base64.Encode(Long));
  WriteLn(TNetEncoding.Base64String.Encode(Long));
  WriteLn(TNetEncoding.Base64URL.EncodeBytesToString(TBytes.Create($FB, $FF, $BF, $FE)), ' ',
    TNetEncoding.Base64.EncodeBytesToString(TBytes.Create($FB, $FF, $BF, $FE)));
  WriteLn(Length(TNetEncoding.Base64URL.DecodeStringToBytes('-_-_')), ' ', TNetEncoding.Base64.Decode(TNetEncoding.Base64.Encode('héllo wörld €')),
    ' ', TEncoding.ASCII.GetString(TNetEncoding.Base64.Encode(TBytes.Create(0, 1, 2))));
  with TBase64Encoding.Create(8, '|') do
  try
    WriteLn(Encode('foobarfoobar'));
  finally
    Free;
  end;
  Input := TStringStream.Create('foobar');
  Output := TStringStream.Create('');
  try
    WriteLn(TNetEncoding.Base64.Encode(Input, Output), ' ', Output.DataString);
  finally
    Input.Free;
    Output.Free;
  end;
  WriteLn('-- URL and HTML');
  WriteLn(TNetEncoding.URL.Encode('a b&c=d/é~-._*'), ' ', TNetEncoding.URL.Decode('a+b%26c%3Dd%2F%C3%A9~'));
  try
    TNetEncoding.URL.Decode('100%');
  except
    on E: Exception do
      WriteLn(E.ClassName, ': ', E.Message);
  end;
  try
    TNetEncoding.URL.Decode('%G1');
  except
    on E: Exception do
      WriteLn(E.ClassName, ': ', E.Message);
  end;
  WriteLn(TNetEncoding.HTML.Encode('<a href="x">Tom & Jerry''s</a>'));
  WriteLn(TNetEncoding.HTML.Decode('&lt;p&gt;&amp;amp; &quot;q&quot; &apos;a&apos; &#65;&#x42; &#x1F600; &nbsp; & x'));
end;

begin
  Hashes;
  HMACs;
  BobJenkins;
  StreamsAndFiles;
  Encodings;
end.

(* Output:
-- MD5
d41d8cd98f00b204e9800998ecf8427e
0cc175b9c0f1b6a831c399e269772661
900150983cd24fb0d6963f7d28e17f72
f96b697d7cb7938d525a2f31aaf161d0
c3fcd3d76192e4007dfb496cca67e13b
d174ab98d277d9f5a5611c2c9f419d9f
57edf4a22be3c955ac49da2e2107b67a
-- SHA-1
da39a3ee5e6b4b0d3255bfef95601890afd80709
a9993e364706816aba3e25717850c26c9cd0d89d
84983e441c3bd26ebaae4aa1f95129e5e54670f1
-- SHA-2
23097d223405d8228642a477bda255b32aadbce4bda0b3f7e36c9da7
75388b16512776cc5dba5da1fd890150b0c6455cb4f58b1952522525
e3b0c44298fc1c149afbf4c8996fb92427ae41e4649b934ca495991b7852b855
ba7816bf8f01cfea414140de5dae2223b00361a396177a9cb410ff61f20015ad
248d6a61d20638b8e5c026930c3e6039a33ce45964ff2167f6ecedd419db06c1
cb00753f45a35e8bb5a03d699ac65007272c32ab0eded1631a8b605a43ff5bed8086072ba1e7cc2358baeca134c825a7
09330c33f71147e83d192fc782cd1b4753111b173b3b05d22fa08086e3b0f712fcc7c71a557e2db966c3e9fa91746039
ddaf35a193617abacc417349ae20413112e6fa4e89a97ea20a9eeee64b55d39a2192992a274fc1a836ba3c23a3feebbd454d4423643ce80e2a9ac94fa54ca49f
8e959b75dae313da8cf4f72814fc143f8f7779c6eb9f7fa17299aeadb6889018501d289e4900f7e4331b99dec4b5433ac7d329eeb6dd26545e96e55b874be909
4634270f707b6a54daae7530460842e20e37ed265ceee9a43e8924aa
53048e2681941ef99b2e29b76b4c7dabe4c2d0c634fc6d46e0e2f13107e7af23
-- a million a's
7707d6ae4e027c70eea2a935c2296f21
34aa973cd4c4daa4f61eeb2bdbad27316534016f
cdc76e5c9914fb9281a1c7e284d73e67f1809a48a497200e046d39ccc7112cd0
-- updates
TRUE TRUE 64 128 16 20 64
EHashException: Cannot update a finalized hash
TRUE
TRUE
d41d8cd98f00b204e9800998ecf8427e 16 TRUE
{90015098-3CD2-4FB0-D696-3F7D28E17F72} 04030201 12345678
-- HMAC
9294727a3638bb1c13f48ef8158bfc9d
750c783e6ab0b503eaa86e310a5db738
effcdf6ae5eb2fa2d27416d5f184df9c259a7c79
a30e01098bc6dbbf45690f3a7e9e6d0f8bbea2a39e6148008fd05e44
5bdcc146bf60754e6a042426089575c75a003f089d2739839dec58b964ec3843
af45d2e376484031617f78d2b58a6b1b9c7ef464f5a01b47e42ec3736322445e8e2240ca5e69e2c78b3239ecfab21649
164b7a7bfcf819e2e395fbe73b56e0a387bd64222e831fd610270cd7ea2505549758bf75c05a994a6d034f65f8f0e6fdcaeab1a34d4a6b4b636e070a38bce737
60e431591ee0b67f0d8a26aacbf5b77f8e0bc6213728c5140546040f0ee37f54
-- Bob Jenkins
DEADBEEF BD5B7DDE 17770551 CD628161
17770551 17770551 4
cd628161 17770551 TRUE
-- streams and files
a9993e364706816aba3e25717850c26c9cd0d89d
TRUE
ba7816bf8f01cfea414140de5dae2223b00361a396177a9cb410ff61f20015ad
900150983cd24fb0d6963f7d28e17f72 20
-- Base64
[][Zg==][Zm8=][Zm9v][Zm9vYg==][Zm9vYmE=][Zm9vYmFy]
[][f][fo][foo][foob][fooba][foobar][foobar]
YmNkZWZnaGlqa2xtbm9wcXJzdHV2d3h5emFiY2RlZmdoaWprbG1ub3BxcnN0dXZ3eHl6YWJjZGVm
Z2hp
YmNkZWZnaGlqa2xtbm9wcXJzdHV2d3h5emFiY2RlZmdoaWprbG1ub3BxcnN0dXZ3eHl6YWJjZGVmZ2hp
-_-__g +/+//g==
3 héllo wörld € AAEC
Zm9vYmFy|Zm9vYmFy
8 Zm9vYmFy
-- URL and HTML
a+b%26c%3Dd%2F%C3%A9~-._%2A a b&c=d/é~
EConvertError: Invalid URL encoded character (%) at position 4
EConvertError: Invalid URL encoded character (%G1) at position 1
&lt;a href=&quot;x&quot;&gt;Tom &amp; Jerry's&lt;/a&gt;
<p>&amp; "q" 'a' AB 😀 &nbsp; & x
*)
