unit System.Hash;

{ Delphi's System.Hash (TO-DO-PAS "Native Pascal: System.Hash and System.NetEncoding"), written from the algorithms'
  standards: MD5 (RFC 1321), SHA-1 and SHA-2 (FIPS 180-4), HMAC (RFC 2104) and Bob Jenkins' lookup3 hash (hashlittle).
  A string is hashed as its UTF-8 bytes, except THashBobJenkins.GetHashValue, which hashes its UTF-16 characters as
  Delphi's comparers do. A digest's text is its bytes in lower-case hexadecimal. }

interface

uses
  System.SysUtils, System.Classes;

type
  EHashException = class(Exception);

  { The state a block hash keeps between updates: its kind, its chaining values, the bytes of the block not yet
    compressed and the count of all bytes; the hashes' own. }
  THashBlockState = record
  private
    FKind: Integer;
    FH32: array[0..7] of Cardinal;
    FH64: array[0..7] of UInt64;
    FBuffer: array[0..127] of Byte;
    FIndex: Integer;
    FCount: UInt64;
    FDigest: TBytes;
  end;

  THash = record
  public
    class function DigestAsInteger(const ADigest: TBytes): Integer; static;
    class function DigestAsString(const ADigest: TBytes): string; static;
    class function DigestAsStringGUID(const ADigest: TBytes): string; static;
    class function ToBigEndian(AValue: Cardinal): Cardinal; overload; static;
    class function ToBigEndian(AValue: UInt64): UInt64; overload; static;
  end;

  THashMD5 = record
  private
    FState: THashBlockState;
  public
    class function Create: THashMD5; static;
    procedure Reset;
    procedure Update(const AData; ALength: Cardinal); overload;
    procedure Update(const AData: TBytes; ALength: Cardinal = 0); overload;
    procedure Update(const Input: string); overload;
    function GetBlockSize: Integer;
    function GetHashSize: Integer;
    function HashAsBytes: TBytes;
    function HashAsString: string;
    class function GetHashBytes(const AData: string): TBytes; overload; static;
    class function GetHashBytes(const AStream: TStream): TBytes; overload; static;
    class function GetHashString(const AString: string): string; overload; static;
    class function GetHashString(const AStream: TStream): string; overload; static;
    class function GetHashBytesFromFile(const AFileName: TFileName): TBytes; static;
    class function GetHashStringFromFile(const AFileName: TFileName): string; static;
    class function GetHMAC(const AData, AKey: string): string; static;
    class function GetHMACAsBytes(const AData, AKey: string): TBytes; overload; static;
    class function GetHMACAsBytes(const AData: string; const AKey: TBytes): TBytes; overload; static;
    class function GetHMACAsBytes(const AData: TBytes; const AKey: string): TBytes; overload; static;
    class function GetHMACAsBytes(const AData, AKey: TBytes): TBytes; overload; static;
  end;

  THashSHA1 = record
  private
    FState: THashBlockState;
  public
    class function Create: THashSHA1; static;
    procedure Reset;
    procedure Update(const AData; ALength: Cardinal); overload;
    procedure Update(const AData: TBytes; ALength: Cardinal = 0); overload;
    procedure Update(const Input: string); overload;
    function GetBlockSize: Integer;
    function GetHashSize: Integer;
    function HashAsBytes: TBytes;
    function HashAsString: string;
    class function GetHashBytes(const AData: string): TBytes; overload; static;
    class function GetHashBytes(const AStream: TStream): TBytes; overload; static;
    class function GetHashString(const AString: string): string; overload; static;
    class function GetHashString(const AStream: TStream): string; overload; static;
    class function GetHashBytesFromFile(const AFileName: TFileName): TBytes; static;
    class function GetHashStringFromFile(const AFileName: TFileName): string; static;
    class function GetHMAC(const AData, AKey: string): string; static;
    class function GetHMACAsBytes(const AData, AKey: string): TBytes; overload; static;
    class function GetHMACAsBytes(const AData: string; const AKey: TBytes): TBytes; overload; static;
    class function GetHMACAsBytes(const AData: TBytes; const AKey: string): TBytes; overload; static;
    class function GetHMACAsBytes(const AData, AKey: TBytes): TBytes; overload; static;
  end;

  THashSHA2 = record
  public type
    TSHA2Version = (SHA224, SHA256, SHA384, SHA512, SHA512_224, SHA512_256);
  private
    FVersion: TSHA2Version;
    FState: THashBlockState;
  public
    class function Create(AHashVersion: TSHA2Version = TSHA2Version.SHA256): THashSHA2; static;
    procedure Reset;
    procedure Update(const AData; ALength: Cardinal); overload;
    procedure Update(const AData: TBytes; ALength: Cardinal = 0); overload;
    procedure Update(const Input: string); overload;
    function GetBlockSize: Integer;
    function GetHashSize: Integer;
    function HashAsBytes: TBytes;
    function HashAsString: string;
    class function GetHashBytes(const AData: string; AHashVersion: TSHA2Version = TSHA2Version.SHA256): TBytes; overload; static;
    class function GetHashBytes(const AStream: TStream; AHashVersion: TSHA2Version = TSHA2Version.SHA256): TBytes; overload; static;
    class function GetHashString(const AString: string; AHashVersion: TSHA2Version = TSHA2Version.SHA256): string; overload; static;
    class function GetHashString(const AStream: TStream; AHashVersion: TSHA2Version = TSHA2Version.SHA256): string; overload; static;
    class function GetHashBytesFromFile(const AFileName: TFileName;
      AHashVersion: TSHA2Version = TSHA2Version.SHA256): TBytes; static;
    class function GetHashStringFromFile(const AFileName: TFileName;
      AHashVersion: TSHA2Version = TSHA2Version.SHA256): string; static;
    class function GetHMAC(const AData, AKey: string; AHashVersion: TSHA2Version = TSHA2Version.SHA256): string; static;
    class function GetHMACAsBytes(const AData, AKey: string;
      AHashVersion: TSHA2Version = TSHA2Version.SHA256): TBytes; overload; static;
    class function GetHMACAsBytes(const AData: string; const AKey: TBytes;
      AHashVersion: TSHA2Version = TSHA2Version.SHA256): TBytes; overload; static;
    class function GetHMACAsBytes(const AData: TBytes; const AKey: string;
      AHashVersion: TSHA2Version = TSHA2Version.SHA256): TBytes; overload; static;
    class function GetHMACAsBytes(const AData, AKey: TBytes;
      AHashVersion: TSHA2Version = TSHA2Version.SHA256): TBytes; overload; static;
  end;

  THashBobJenkins = record
  private
    FHash: Integer;
  public
    class function Create: THashBobJenkins; static;
    procedure Reset(AInitialValue: Integer = 0);
    procedure Update(const AData; ALength: Cardinal); overload;
    procedure Update(const AData: TBytes; ALength: Cardinal = 0); overload;
    procedure Update(const Input: string); overload;
    function HashAsBytes: TBytes;
    function HashAsInteger: Integer;
    function HashAsString: string;
    class function GetHashBytes(const AData: string): TBytes; static;
    class function GetHashString(const AString: string): string; static;
    class function GetHashValue(const AData: string): Integer; overload; static;
    class function GetHashValue(const AData; ALength: Integer; AInitialValue: Integer = 0): Integer; overload; static;
  end;

implementation

{$POINTERMATH ON}

const
  KindMD5 = 0;
  KindSHA1 = 1;
  KindSHA256 = 2;
  KindSHA512 = 3;

  SFinalized = 'Cannot update a finalized hash';

  { RFC 1321's table, the integer parts of 2^32 times the sines' absolute values, and its rotations. }
  MD5Table: array[0..63] of Cardinal = (
    $D76AA478, $E8C7B756, $242070DB, $C1BDCEEE, $F57C0FAF, $4787C62A, $A8304613, $FD469501,
    $698098D8, $8B44F7AF, $FFFF5BB1, $895CD7BE, $6B901122, $FD987193, $A679438E, $49B40821,
    $F61E2562, $C040B340, $265E5A51, $E9B6C7AA, $D62F105D, $02441453, $D8A1E681, $E7D3FBC8,
    $21E1CDE6, $C33707D6, $F4D50D87, $455A14ED, $A9E3E905, $FCEFA3F8, $676F02D9, $8D2A4C8A,
    $FFFA3942, $8771F681, $6D9D6122, $FDE5380C, $A4BEEA44, $4BDECFA9, $F6BB4B60, $BEBFBC70,
    $289B7EC6, $EAA127FA, $D4EF3085, $04881D05, $D9D4D039, $E6DB99E5, $1FA27CF8, $C4AC5665,
    $F4292244, $432AFF97, $AB9423A7, $FC93A039, $655B59C3, $8F0CCC92, $FFEFF47D, $85845DD1,
    $6FA87E4F, $FE2CE6E0, $A3014314, $4E0811A1, $F7537E82, $BD3AF235, $2AD7D2BB, $EB86D391);
  MD5Shifts: array[0..15] of Byte = (7, 12, 17, 22, 5, 9, 14, 20, 4, 11, 16, 23, 6, 10, 15, 21);

  { FIPS 180-4's constants: the first 32 bits of the fractional parts of the first 64 primes' cube roots (SHA-256), and
    their 64 bits for the first 80 primes (SHA-512). }
  SHA256Table: array[0..63] of Cardinal = (
    $428A2F98, $71374491, $B5C0FBCF, $E9B5DBA5, $3956C25B, $59F111F1, $923F82A4, $AB1C5ED5,
    $D807AA98, $12835B01, $243185BE, $550C7DC3, $72BE5D74, $80DEB1FE, $9BDC06A7, $C19BF174,
    $E49B69C1, $EFBE4786, $0FC19DC6, $240CA1CC, $2DE92C6F, $4A7484AA, $5CB0A9DC, $76F988DA,
    $983E5152, $A831C66D, $B00327C8, $BF597FC7, $C6E00BF3, $D5A79147, $06CA6351, $14292967,
    $27B70A85, $2E1B2138, $4D2C6DFC, $53380D13, $650A7354, $766A0ABB, $81C2C92E, $92722C85,
    $A2BFE8A1, $A81A664B, $C24B8B70, $C76C51A3, $D192E819, $D6990624, $F40E3585, $106AA070,
    $19A4C116, $1E376C08, $2748774C, $34B0BCB5, $391C0CB3, $4ED8AA4A, $5B9CCA4F, $682E6FF3,
    $748F82EE, $78A5636F, $84C87814, $8CC70208, $90BEFFFA, $A4506CEB, $BEF9A3F7, $C67178F2);
  SHA512Table: array[0..79] of UInt64 = (
    $428A2F98D728AE22, $7137449123EF65CD, $B5C0FBCFEC4D3B2F, $E9B5DBA58189DBBC,
    $3956C25BF348B538, $59F111F1B605D019, $923F82A4AF194F9B, $AB1C5ED5DA6D8118,
    $D807AA98A3030242, $12835B0145706FBE, $243185BE4EE4B28C, $550C7DC3D5FFB4E2,
    $72BE5D74F27B896F, $80DEB1FE3B1696B1, $9BDC06A725C71235, $C19BF174CF692694,
    $E49B69C19EF14AD2, $EFBE4786384F25E3, $0FC19DC68B8CD5B5, $240CA1CC77AC9C65,
    $2DE92C6F592B0275, $4A7484AA6EA6E483, $5CB0A9DCBD41FBD4, $76F988DA831153B5,
    $983E5152EE66DFAB, $A831C66D2DB43210, $B00327C898FB213F, $BF597FC7BEEF0EE4,
    $C6E00BF33DA88FC2, $D5A79147930AA725, $06CA6351E003826F, $142929670A0E6E70,
    $27B70A8546D22FFC, $2E1B21385C26C926, $4D2C6DFC5AC42AED, $53380D139D95B3DF,
    $650A73548BAF63DE, $766A0ABB3C77B2A8, $81C2C92E47EDAEE6, $92722C851482353B,
    $A2BFE8A14CF10364, $A81A664BBC423001, $C24B8B70D0F89791, $C76C51A30654BE30,
    $D192E819D6EF5218, $D69906245565A910, $F40E35855771202A, $106AA07032BBD1B8,
    $19A4C116B8D2D0C8, $1E376C085141AB53, $2748774CDF8EEB99, $34B0BCB5E19B48A8,
    $391C0CB3C5C95A63, $4ED8AA4AE3418ACB, $5B9CCA4F7763E373, $682E6FF3D6B2B8A3,
    $748F82EE5DEFB2FC, $78A5636F43172F60, $84C87814A1F0AB72, $8CC702081A6439EC,
    $90BEFFFA23631E28, $A4506CEBDE82BDE9, $BEF9A3F7B2C67915, $C67178F2E372532B,
    $CA273ECEEA26619C, $D186B8C721C0C207, $EADA7DD6CDE0EB1E, $F57D4F7FEE6ED178,
    $06F067AA72176FBA, $0A637DC5A2C898A6, $113F9804BEF90DAE, $1B710B35131C471B,
    $28DB77F523047D84, $32CAAB7B40C72493, $3C9EBE0A15C9BEBC, $431D67C49C100D4C,
    $4CC5D4BECB3E42B6, $597F299CFC657E2A, $5FCB6FAB3AD6FAEC, $6C44198C4A475817);

  { The initial values: SHA-224's and SHA-256's, then SHA-384's, SHA-512's, SHA-512/224's and SHA-512/256's. }
  SHA224Initial: array[0..7] of Cardinal = ($C1059ED8, $367CD507, $3070DD17, $F70E5939, $FFC00B31, $68581511, $64F98FA7, $BEFA4FA4);
  SHA256Initial: array[0..7] of Cardinal = ($6A09E667, $BB67AE85, $3C6EF372, $A54FF53A, $510E527F, $9B05688C, $1F83D9AB, $5BE0CD19);
  SHA384Initial: array[0..7] of UInt64 = ($CBBB9D5DC1059ED8, $629A292A367CD507, $9159015A3070DD17, $152FECD8F70E5939,
    $67332667FFC00B31, $8EB44A8768581511, $DB0C2E0D64F98FA7, $47B5481DBEFA4FA4);
  SHA512Initial: array[0..7] of UInt64 = ($6A09E667F3BCC908, $BB67AE8584CAA73B, $3C6EF372FE94F82B, $A54FF53A5F1D36F1,
    $510E527FADE682D1, $9B05688C2B3E6C1F, $1F83D9ABFB41BD6B, $5BE0CD19137E2179);
  SHA512_224Initial: array[0..7] of UInt64 = ($8C3D37C819544DA2, $73E1996689DCD4D6, $1DFAB7AE32FF9C82, $679DD514582F9FCF,
    $0F6D2B697BD44DA8, $77E36F7304C48942, $3F9D85A86A1D36C8, $1112E6AD91D692A1);
  SHA512_256Initial: array[0..7] of UInt64 = ($22312194FC2BF72C, $9F555FA3C84C64C2, $2393B86B6F53B151, $963877195940EABD,
    $96283EE2A88EFFE3, $BE5E1E2553863992, $2B0199FC2C85B8AA, $0EB72DDC81C52CA2);

function Rol(X: Cardinal; N: Integer): Cardinal; inline;
begin
  Result := (X shl N) or (X shr (32 - N));
end;

function Ror(X: Cardinal; N: Integer): Cardinal; inline;
begin
  Result := (X shr N) or (X shl (32 - N));
end;

function Ror64(X: UInt64; N: Integer): UInt64; inline;
begin
  Result := (X shr N) or (X shl (64 - N));
end;

function BigEndian32(P: PByte): Cardinal; inline;
begin
  Result := (Cardinal(P[0]) shl 24) or (Cardinal(P[1]) shl 16) or (Cardinal(P[2]) shl 8) or Cardinal(P[3]);
end;

function BigEndian64(P: PByte): UInt64; inline;
begin
  Result := (UInt64(BigEndian32(P)) shl 32) or BigEndian32(P + 4);
end;

function LittleEndian32(P: PByte): Cardinal; inline;
begin
  Result := Cardinal(P[0]) or (Cardinal(P[1]) shl 8) or (Cardinal(P[2]) shl 16) or (Cardinal(P[3]) shl 24);
end;

procedure CompressMD5(var S: THashBlockState; P: PByte);
var
  X: array[0..15] of Cardinal;
  A, B, C, D, F, Rotated: Cardinal;
  I, G: Integer;
begin
  for I := 0 to 15 do
    X[I] := LittleEndian32(P + I * 4);
  A := S.FH32[0];
  B := S.FH32[1];
  C := S.FH32[2];
  D := S.FH32[3];
  for I := 0 to 63 do
  begin
    case I div 16 of
      0:
        begin
          F := (B and C) or (not B and D);
          G := I;
        end;
      1:
        begin
          F := (D and B) or (not D and C);
          G := (5 * I + 1) mod 16;
        end;
      2:
        begin
          F := B xor C xor D;
          G := (3 * I + 5) mod 16;
        end;
    else
      F := C xor (B or not D);
      G := (7 * I) mod 16;
    end;
    Rotated := Rol(A + F + MD5Table[I] + X[G], MD5Shifts[(I div 16) * 4 + I mod 4]);
    A := D;
    D := C;
    C := B;
    B := B + Rotated;
  end;
  S.FH32[0] := S.FH32[0] + A;
  S.FH32[1] := S.FH32[1] + B;
  S.FH32[2] := S.FH32[2] + C;
  S.FH32[3] := S.FH32[3] + D;
end;

procedure CompressSHA1(var S: THashBlockState; P: PByte);
var
  W: array[0..79] of Cardinal;
  A, B, C, D, E, F, K, T: Cardinal;
  I: Integer;
begin
  for I := 0 to 15 do
    W[I] := BigEndian32(P + I * 4);
  for I := 16 to 79 do
    W[I] := Rol(W[I - 3] xor W[I - 8] xor W[I - 14] xor W[I - 16], 1);
  A := S.FH32[0];
  B := S.FH32[1];
  C := S.FH32[2];
  D := S.FH32[3];
  E := S.FH32[4];
  for I := 0 to 79 do
  begin
    case I div 20 of
      0:
        begin
          F := (B and C) or (not B and D);
          K := $5A827999;
        end;
      1:
        begin
          F := B xor C xor D;
          K := $6ED9EBA1;
        end;
      2:
        begin
          F := (B and C) or (B and D) or (C and D);
          K := $8F1BBCDC;
        end;
    else
      F := B xor C xor D;
      K := $CA62C1D6;
    end;
    T := Rol(A, 5) + F + E + K + W[I];
    E := D;
    D := C;
    C := Rol(B, 30);
    B := A;
    A := T;
  end;
  S.FH32[0] := S.FH32[0] + A;
  S.FH32[1] := S.FH32[1] + B;
  S.FH32[2] := S.FH32[2] + C;
  S.FH32[3] := S.FH32[3] + D;
  S.FH32[4] := S.FH32[4] + E;
end;

procedure CompressSHA256(var S: THashBlockState; P: PByte);
var
  W: array[0..63] of Cardinal;
  V: array[0..7] of Cardinal;
  T1, T2: Cardinal;
  I: Integer;
begin
  for I := 0 to 15 do
    W[I] := BigEndian32(P + I * 4);
  for I := 16 to 63 do
    W[I] := (Ror(W[I - 2], 17) xor Ror(W[I - 2], 19) xor (W[I - 2] shr 10)) + W[I - 7]
      + (Ror(W[I - 15], 7) xor Ror(W[I - 15], 18) xor (W[I - 15] shr 3)) + W[I - 16];
  for I := 0 to 7 do
    V[I] := S.FH32[I];
  for I := 0 to 63 do
  begin
    T1 := V[7] + (Ror(V[4], 6) xor Ror(V[4], 11) xor Ror(V[4], 25)) + ((V[4] and V[5]) xor (not V[4] and V[6]))
      + SHA256Table[I] + W[I];
    T2 := (Ror(V[0], 2) xor Ror(V[0], 13) xor Ror(V[0], 22)) + ((V[0] and V[1]) xor (V[0] and V[2]) xor (V[1] and V[2]));
    V[7] := V[6];
    V[6] := V[5];
    V[5] := V[4];
    V[4] := V[3] + T1;
    V[3] := V[2];
    V[2] := V[1];
    V[1] := V[0];
    V[0] := T1 + T2;
  end;
  for I := 0 to 7 do
    S.FH32[I] := S.FH32[I] + V[I];
end;

procedure CompressSHA512(var S: THashBlockState; P: PByte);
var
  W: array[0..79] of UInt64;
  V: array[0..7] of UInt64;
  T1, T2: UInt64;
  I: Integer;
begin
  for I := 0 to 15 do
    W[I] := BigEndian64(P + I * 8);
  for I := 16 to 79 do
    W[I] := (Ror64(W[I - 2], 19) xor Ror64(W[I - 2], 61) xor (W[I - 2] shr 6)) + W[I - 7]
      + (Ror64(W[I - 15], 1) xor Ror64(W[I - 15], 8) xor (W[I - 15] shr 7)) + W[I - 16];
  for I := 0 to 7 do
    V[I] := S.FH64[I];
  for I := 0 to 79 do
  begin
    T1 := V[7] + (Ror64(V[4], 14) xor Ror64(V[4], 18) xor Ror64(V[4], 41)) + ((V[4] and V[5]) xor (not V[4] and V[6]))
      + SHA512Table[I] + W[I];
    T2 := (Ror64(V[0], 28) xor Ror64(V[0], 34) xor Ror64(V[0], 39)) + ((V[0] and V[1]) xor (V[0] and V[2]) xor (V[1] and V[2]));
    V[7] := V[6];
    V[6] := V[5];
    V[5] := V[4];
    V[4] := V[3] + T1;
    V[3] := V[2];
    V[2] := V[1];
    V[1] := V[0];
    V[0] := T1 + T2;
  end;
  for I := 0 to 7 do
    S.FH64[I] := S.FH64[I] + V[I];
end;

function BlockSizeOf(const S: THashBlockState): Integer;
begin
  if S.FKind = KindSHA512 then
    Result := 128
  else
    Result := 64;
end;

procedure Compress(var S: THashBlockState; P: PByte);
begin
  case S.FKind of
    KindMD5: CompressMD5(S, P);
    KindSHA1: CompressSHA1(S, P);
    KindSHA256: CompressSHA256(S, P);
  else
    CompressSHA512(S, P);
  end;
end;

procedure StartBlocks(var S: THashBlockState; Kind: Integer);
begin
  FillChar(S.FH32, SizeOf(S.FH32), 0);
  FillChar(S.FH64, SizeOf(S.FH64), 0);
  S.FKind := Kind;
  S.FIndex := 0;
  S.FCount := 0;
  S.FDigest := nil;
end;

{ The bytes given, compressed a block at a time, the rest kept for the next. EHashException once the hash is
  finished. }
procedure AddBytes(var S: THashBlockState; P: PByte; Count: NativeUInt);
var
  Size, Take: Integer;
begin
  if S.FDigest <> nil then
    raise EHashException.Create(SFinalized);
  Size := BlockSizeOf(S);
  Inc(S.FCount, Count);
  while Count > 0 do
  begin
    if (S.FIndex = 0) and (Count >= NativeUInt(Size)) then
    begin
      Compress(S, P);
      Inc(P, Size);
      Dec(Count, Size);
      Continue;
    end;
    Take := Size - S.FIndex;
    if NativeUInt(Take) > Count then
      Take := Count;
    Move(P^, S.FBuffer[S.FIndex], Take);
    Inc(S.FIndex, Take);
    Inc(P, Take);
    Dec(Count, Take);
    if S.FIndex = Size then
    begin
      Compress(S, @S.FBuffer[0]);
      S.FIndex := 0;
    end;
  end;
end;

{ The digest of Size bytes, the padding and the bit count added (little-endian for MD5, big-endian else, in 16 bytes
  for SHA-512); kept, so that later calls give it again. }
function FinishBlocks(var S: THashBlockState; Size: Integer): TBytes;
var
  Block, LengthBytes, I: Integer;
  Bits: UInt64;
begin
  if S.FDigest <> nil then
    Exit(Copy(S.FDigest));
  Block := BlockSizeOf(S);
  if Block = 128 then
    LengthBytes := 16
  else
    LengthBytes := 8;
  Bits := S.FCount * 8;
  S.FBuffer[S.FIndex] := $80;
  Inc(S.FIndex);
  if S.FIndex > Block - LengthBytes then
  begin
    FillChar(S.FBuffer[S.FIndex], Block - S.FIndex, 0);
    Compress(S, @S.FBuffer[0]);
    S.FIndex := 0;
  end;
  FillChar(S.FBuffer[S.FIndex], Block - S.FIndex, 0);
  for I := 0 to 7 do
    if S.FKind = KindMD5 then
      S.FBuffer[Block - 8 + I] := Byte(Bits shr (8 * I))
    else
      S.FBuffer[Block - 1 - I] := Byte(Bits shr (8 * I));
  Compress(S, @S.FBuffer[0]);
  SetLength(Result, Size);
  for I := 0 to Size - 1 do
    case S.FKind of
      KindMD5: Result[I] := Byte(S.FH32[I div 4] shr (8 * (I mod 4)));
      KindSHA512: Result[I] := Byte(S.FH64[I div 8] shr (8 * (7 - I mod 8)));
    else
      Result[I] := Byte(S.FH32[I div 4] shr (8 * (3 - I mod 4)));
    end;
  S.FDigest := Copy(Result);
end;

function Utf8Of(const S: string): TBytes;
begin
  Result := TEncoding.UTF8.GetBytes(S);
end;

{ THash }

class function THash.DigestAsInteger(const ADigest: TBytes): Integer;
begin
  if Length(ADigest) <> 4 then
    raise EHashException.Create('Digest size must be 4 to generate an Integer');
  Result := Integer((Cardinal(ADigest[0]) shl 24) or (Cardinal(ADigest[1]) shl 16) or (Cardinal(ADigest[2]) shl 8)
    or Cardinal(ADigest[3]));
end;

class function THash.DigestAsString(const ADigest: TBytes): string;
const
  Digits: string = '0123456789abcdef';
var
  I: Integer;
begin
  SetLength(Result, Length(ADigest) * 2);
  for I := 0 to High(ADigest) do
  begin
    Result[I * 2 + 1] := Digits[ADigest[I] shr 4 + 1];
    Result[I * 2 + 2] := Digits[ADigest[I] and 15 + 1];
  end;
end;

{ A 16-byte digest as a GUID's text in braces, its bytes in order, in upper case. }
class function THash.DigestAsStringGUID(const ADigest: TBytes): string;
var
  Text: string;
begin
  if Length(ADigest) <> 16 then
    raise EHashException.Create('Digest size must be 16 to generate a GUID');
  Text := UpperCase(DigestAsString(ADigest));
  Result := '{' + Copy(Text, 1, 8) + '-' + Copy(Text, 9, 4) + '-' + Copy(Text, 13, 4) + '-' + Copy(Text, 17, 4) + '-'
    + Copy(Text, 21, 12) + '}';
end;

class function THash.ToBigEndian(AValue: Cardinal): Cardinal;
begin
  Result := (AValue shr 24) or ((AValue shr 8) and $FF00) or ((AValue shl 8) and $FF0000) or (AValue shl 24);
end;

class function THash.ToBigEndian(AValue: UInt64): UInt64;
begin
  Result := (UInt64(ToBigEndian(Cardinal(AValue))) shl 32) or ToBigEndian(Cardinal(AValue shr 32));
end;

{ The algorithms: MD5, SHA-1, then SHA-2's versions in TSHA2Version's order. }
const
  AlgorithmMD5 = 0;
  AlgorithmSHA1 = 1;
  AlgorithmSHA2 = 2;
  DigestSizes: array[0..7] of Integer = (16, 20, 28, 32, 48, 64, 28, 32);
  StartValues: array[0..4] of Cardinal = ($67452301, $EFCDAB89, $98BADCFE, $10325476, $C3D2E1F0);

procedure StartAlgorithm(var S: THashBlockState; Algorithm: Integer);
var
  I: Integer;
begin
  case Algorithm of
    AlgorithmMD5, AlgorithmSHA1:
      begin
        StartBlocks(S, Algorithm);
        for I := 0 to 4 do
          S.FH32[I] := StartValues[I];
      end;
    2, 3:
      begin
        StartBlocks(S, KindSHA256);
        for I := 0 to 7 do
          if Algorithm = 2 then
            S.FH32[I] := SHA224Initial[I]
          else
            S.FH32[I] := SHA256Initial[I];
      end;
  else
    StartBlocks(S, KindSHA512);
    for I := 0 to 7 do
      case Algorithm of
        4: S.FH64[I] := SHA384Initial[I];
        5: S.FH64[I] := SHA512Initial[I];
        6: S.FH64[I] := SHA512_224Initial[I];
      else
        S.FH64[I] := SHA512_256Initial[I];
      end;
  end;
end;

procedure AddArray(var S: THashBlockState; const Data: TBytes; Count: Cardinal);
begin
  if Count = 0 then
    Count := Length(Data);
  if Count > 0 then
    AddBytes(S, @Data[0], Count);
end;

function DigestOf(Algorithm: Integer; const Data: TBytes): TBytes;
var
  S: THashBlockState;
begin
  StartAlgorithm(S, Algorithm);
  AddArray(S, Data, 0);
  Result := FinishBlocks(S, DigestSizes[Algorithm]);
end;

{ A stream's bytes from its position to its end. }
function StreamDigest(Algorithm: Integer; const AStream: TStream): TBytes;
var
  S: THashBlockState;
  Buffer: TBytes;
  Count: Integer;
begin
  StartAlgorithm(S, Algorithm);
  SetLength(Buffer, 4096);
  repeat
    Count := AStream.Read(Buffer[0], Length(Buffer));
    if Count > 0 then
      AddBytes(S, @Buffer[0], Count);
  until Count <= 0;
  Result := FinishBlocks(S, DigestSizes[Algorithm]);
end;

function FileDigest(Algorithm: Integer; const AFileName: TFileName): TBytes;
var
  Stream: TFileStream;
begin
  Stream := TFileStream.Create(AFileName, fmOpenRead or fmShareDenyWrite);
  try
    Result := StreamDigest(Algorithm, Stream);
  finally
    Stream.Free;
  end;
end;

{ RFC 2104's HMAC: the key hashed where it is longer than a block, padded with zeros to one, and the hash of the key
  xor $5C followed by the hash of the key xor $36 followed by the data. }
function HMACOf(Algorithm: Integer; const Data, Key: TBytes): TBytes;
var
  Block, I: Integer;
  K, Inner, Outer: TBytes;
begin
  if Algorithm in [4..7] then
    Block := 128
  else
    Block := 64;
  if Length(Key) > Block then
    K := DigestOf(Algorithm, Key)
  else
    K := Copy(Key);
  I := Length(K);
  SetLength(K, Block);
  while I < Block do
  begin
    K[I] := 0;
    Inc(I);
  end;
  SetLength(Inner, Block + Length(Data));
  for I := 0 to Block - 1 do
    Inner[I] := K[I] xor $36;
  if Length(Data) > 0 then
    Move(Data[0], Inner[Block], Length(Data));
  Inner := DigestOf(Algorithm, Inner);
  SetLength(Outer, Block + Length(Inner));
  for I := 0 to Block - 1 do
    Outer[I] := K[I] xor $5C;
  Move(Inner[0], Outer[Block], Length(Inner));
  Result := DigestOf(Algorithm, Outer);
end;

{ THashMD5 }

class function THashMD5.Create: THashMD5;
begin
  Result.Reset;
end;

procedure THashMD5.Reset;
begin
  StartAlgorithm(FState, AlgorithmMD5);
end;

procedure THashMD5.Update(const AData; ALength: Cardinal);
begin
  AddBytes(FState, @AData, ALength);
end;

procedure THashMD5.Update(const AData: TBytes; ALength: Cardinal);
begin
  AddArray(FState, AData, ALength);
end;

procedure THashMD5.Update(const Input: string);
begin
  AddArray(FState, Utf8Of(Input), 0);
end;

function THashMD5.GetBlockSize: Integer;
begin
  Result := 64;
end;

function THashMD5.GetHashSize: Integer;
begin
  Result := 16;
end;

function THashMD5.HashAsBytes: TBytes;
begin
  Result := FinishBlocks(FState, 16);
end;

function THashMD5.HashAsString: string;
begin
  Result := THash.DigestAsString(HashAsBytes);
end;

class function THashMD5.GetHashBytes(const AData: string): TBytes;
begin
  Result := DigestOf(AlgorithmMD5, Utf8Of(AData));
end;

class function THashMD5.GetHashBytes(const AStream: TStream): TBytes;
begin
  Result := StreamDigest(AlgorithmMD5, AStream);
end;

class function THashMD5.GetHashString(const AString: string): string;
begin
  Result := THash.DigestAsString(GetHashBytes(AString));
end;

class function THashMD5.GetHashString(const AStream: TStream): string;
begin
  Result := THash.DigestAsString(GetHashBytes(AStream));
end;

class function THashMD5.GetHashBytesFromFile(const AFileName: TFileName): TBytes;
begin
  Result := FileDigest(AlgorithmMD5, AFileName);
end;

class function THashMD5.GetHashStringFromFile(const AFileName: TFileName): string;
begin
  Result := THash.DigestAsString(GetHashBytesFromFile(AFileName));
end;

class function THashMD5.GetHMAC(const AData, AKey: string): string;
begin
  Result := THash.DigestAsString(GetHMACAsBytes(AData, AKey));
end;

class function THashMD5.GetHMACAsBytes(const AData, AKey: string): TBytes;
begin
  Result := HMACOf(AlgorithmMD5, Utf8Of(AData), Utf8Of(AKey));
end;

class function THashMD5.GetHMACAsBytes(const AData: string; const AKey: TBytes): TBytes;
begin
  Result := HMACOf(AlgorithmMD5, Utf8Of(AData), AKey);
end;

class function THashMD5.GetHMACAsBytes(const AData: TBytes; const AKey: string): TBytes;
begin
  Result := HMACOf(AlgorithmMD5, AData, Utf8Of(AKey));
end;

class function THashMD5.GetHMACAsBytes(const AData, AKey: TBytes): TBytes;
begin
  Result := HMACOf(AlgorithmMD5, AData, AKey);
end;

{ THashSHA1 }

class function THashSHA1.Create: THashSHA1;
begin
  Result.Reset;
end;

procedure THashSHA1.Reset;
begin
  StartAlgorithm(FState, AlgorithmSHA1);
end;

procedure THashSHA1.Update(const AData; ALength: Cardinal);
begin
  AddBytes(FState, @AData, ALength);
end;

procedure THashSHA1.Update(const AData: TBytes; ALength: Cardinal);
begin
  AddArray(FState, AData, ALength);
end;

procedure THashSHA1.Update(const Input: string);
begin
  AddArray(FState, Utf8Of(Input), 0);
end;

function THashSHA1.GetBlockSize: Integer;
begin
  Result := 64;
end;

function THashSHA1.GetHashSize: Integer;
begin
  Result := 20;
end;

function THashSHA1.HashAsBytes: TBytes;
begin
  Result := FinishBlocks(FState, 20);
end;

function THashSHA1.HashAsString: string;
begin
  Result := THash.DigestAsString(HashAsBytes);
end;

class function THashSHA1.GetHashBytes(const AData: string): TBytes;
begin
  Result := DigestOf(AlgorithmSHA1, Utf8Of(AData));
end;

class function THashSHA1.GetHashBytes(const AStream: TStream): TBytes;
begin
  Result := StreamDigest(AlgorithmSHA1, AStream);
end;

class function THashSHA1.GetHashString(const AString: string): string;
begin
  Result := THash.DigestAsString(GetHashBytes(AString));
end;

class function THashSHA1.GetHashString(const AStream: TStream): string;
begin
  Result := THash.DigestAsString(GetHashBytes(AStream));
end;

class function THashSHA1.GetHashBytesFromFile(const AFileName: TFileName): TBytes;
begin
  Result := FileDigest(AlgorithmSHA1, AFileName);
end;

class function THashSHA1.GetHashStringFromFile(const AFileName: TFileName): string;
begin
  Result := THash.DigestAsString(GetHashBytesFromFile(AFileName));
end;

class function THashSHA1.GetHMAC(const AData, AKey: string): string;
begin
  Result := THash.DigestAsString(GetHMACAsBytes(AData, AKey));
end;

class function THashSHA1.GetHMACAsBytes(const AData, AKey: string): TBytes;
begin
  Result := HMACOf(AlgorithmSHA1, Utf8Of(AData), Utf8Of(AKey));
end;

class function THashSHA1.GetHMACAsBytes(const AData: string; const AKey: TBytes): TBytes;
begin
  Result := HMACOf(AlgorithmSHA1, Utf8Of(AData), AKey);
end;

class function THashSHA1.GetHMACAsBytes(const AData: TBytes; const AKey: string): TBytes;
begin
  Result := HMACOf(AlgorithmSHA1, AData, Utf8Of(AKey));
end;

class function THashSHA1.GetHMACAsBytes(const AData, AKey: TBytes): TBytes;
begin
  Result := HMACOf(AlgorithmSHA1, AData, AKey);
end;

{ THashSHA2 }

class function THashSHA2.Create(AHashVersion: TSHA2Version): THashSHA2;
begin
  Result.FVersion := AHashVersion;
  Result.Reset;
end;

procedure THashSHA2.Reset;
begin
  StartAlgorithm(FState, AlgorithmSHA2 + Ord(FVersion));
end;

procedure THashSHA2.Update(const AData; ALength: Cardinal);
begin
  AddBytes(FState, @AData, ALength);
end;

procedure THashSHA2.Update(const AData: TBytes; ALength: Cardinal);
begin
  AddArray(FState, AData, ALength);
end;

procedure THashSHA2.Update(const Input: string);
begin
  AddArray(FState, Utf8Of(Input), 0);
end;

function THashSHA2.GetBlockSize: Integer;
begin
  if FVersion in [TSHA2Version.SHA224, TSHA2Version.SHA256] then
    Result := 64
  else
    Result := 128;
end;

function THashSHA2.GetHashSize: Integer;
begin
  Result := DigestSizes[AlgorithmSHA2 + Ord(FVersion)];
end;

function THashSHA2.HashAsBytes: TBytes;
begin
  Result := FinishBlocks(FState, GetHashSize);
end;

function THashSHA2.HashAsString: string;
begin
  Result := THash.DigestAsString(HashAsBytes);
end;

class function THashSHA2.GetHashBytes(const AData: string; AHashVersion: TSHA2Version): TBytes;
begin
  Result := DigestOf(AlgorithmSHA2 + Ord(AHashVersion), Utf8Of(AData));
end;

class function THashSHA2.GetHashBytes(const AStream: TStream; AHashVersion: TSHA2Version): TBytes;
begin
  Result := StreamDigest(AlgorithmSHA2 + Ord(AHashVersion), AStream);
end;

class function THashSHA2.GetHashString(const AString: string; AHashVersion: TSHA2Version): string;
begin
  Result := THash.DigestAsString(GetHashBytes(AString, AHashVersion));
end;

class function THashSHA2.GetHashString(const AStream: TStream; AHashVersion: TSHA2Version): string;
begin
  Result := THash.DigestAsString(GetHashBytes(AStream, AHashVersion));
end;

class function THashSHA2.GetHashBytesFromFile(const AFileName: TFileName; AHashVersion: TSHA2Version): TBytes;
begin
  Result := FileDigest(AlgorithmSHA2 + Ord(AHashVersion), AFileName);
end;

class function THashSHA2.GetHashStringFromFile(const AFileName: TFileName; AHashVersion: TSHA2Version): string;
begin
  Result := THash.DigestAsString(GetHashBytesFromFile(AFileName, AHashVersion));
end;

class function THashSHA2.GetHMAC(const AData, AKey: string; AHashVersion: TSHA2Version): string;
begin
  Result := THash.DigestAsString(GetHMACAsBytes(AData, AKey, AHashVersion));
end;

class function THashSHA2.GetHMACAsBytes(const AData, AKey: string; AHashVersion: TSHA2Version): TBytes;
begin
  Result := HMACOf(AlgorithmSHA2 + Ord(AHashVersion), Utf8Of(AData), Utf8Of(AKey));
end;

class function THashSHA2.GetHMACAsBytes(const AData: string; const AKey: TBytes; AHashVersion: TSHA2Version): TBytes;
begin
  Result := HMACOf(AlgorithmSHA2 + Ord(AHashVersion), Utf8Of(AData), AKey);
end;

class function THashSHA2.GetHMACAsBytes(const AData: TBytes; const AKey: string; AHashVersion: TSHA2Version): TBytes;
begin
  Result := HMACOf(AlgorithmSHA2 + Ord(AHashVersion), AData, Utf8Of(AKey));
end;

class function THashSHA2.GetHMACAsBytes(const AData, AKey: TBytes; AHashVersion: TSHA2Version): TBytes;
begin
  Result := HMACOf(AlgorithmSHA2 + Ord(AHashVersion), AData, AKey);
end;

{ Bob Jenkins' lookup3 hashlittle: the bytes in twelves mixed into three words, the last ones added little-endian and
  the words mixed a last time; nothing more where no byte is left. }

procedure Mix(var A, B, C: Cardinal);
begin
  A := A - C;  A := A xor Rol(C, 4);  C := C + B;
  B := B - A;  B := B xor Rol(A, 6);  A := A + C;
  C := C - B;  C := C xor Rol(B, 8);  B := B + A;
  A := A - C;  A := A xor Rol(C, 16);  C := C + B;
  B := B - A;  B := B xor Rol(A, 19);  A := A + C;
  C := C - B;  C := C xor Rol(B, 4);  B := B + A;
end;

procedure Final(var A, B, C: Cardinal);
begin
  C := C xor B;  C := C - Rol(B, 14);
  A := A xor C;  A := A - Rol(C, 11);
  B := B xor A;  B := B - Rol(A, 25);
  C := C xor B;  C := C - Rol(B, 16);
  A := A xor C;  A := A - Rol(C, 4);
  B := B xor A;  B := B - Rol(A, 14);
  C := C xor B;  C := C - Rol(B, 24);
end;

function HashLittle(P: PByte; Count: Integer; InitialValue: Integer): Integer;
var
  A, B, C: Cardinal;
  I: Integer;
begin
  A := $DEADBEEF + Cardinal(Count) + Cardinal(InitialValue);
  B := A;
  C := A;
  while Count > 12 do
  begin
    A := A + LittleEndian32(P);
    B := B + LittleEndian32(P + 4);
    C := C + LittleEndian32(P + 8);
    Mix(A, B, C);
    Dec(Count, 12);
    Inc(P, 12);
  end;
  if Count = 0 then
    Exit(Integer(C));
  for I := 0 to Count - 1 do
    case I div 4 of
      0: A := A + (Cardinal(P[I]) shl (8 * (I mod 4)));
      1: B := B + (Cardinal(P[I]) shl (8 * (I mod 4)));
    else
      C := C + (Cardinal(P[I]) shl (8 * (I mod 4)));
    end;
  Final(A, B, C);
  Result := Integer(C);
end;

{ THashBobJenkins }

class function THashBobJenkins.Create: THashBobJenkins;
begin
  Result.Reset;
end;

procedure THashBobJenkins.Reset(AInitialValue: Integer);
begin
  FHash := AInitialValue;
end;

{ The bytes hashed with the hash so far as the initial value. }
procedure THashBobJenkins.Update(const AData; ALength: Cardinal);
begin
  FHash := HashLittle(@AData, ALength, FHash);
end;

procedure THashBobJenkins.Update(const AData: TBytes; ALength: Cardinal);
begin
  if ALength = 0 then
    ALength := Length(AData);
  if ALength > 0 then
    FHash := HashLittle(@AData[0], ALength, FHash)
  else
    FHash := HashLittle(nil, 0, FHash);
end;

procedure THashBobJenkins.Update(const Input: string);
begin
  Update(Utf8Of(Input), 0);
end;

{ The hash's four bytes, the most significant first. }
function THashBobJenkins.HashAsBytes: TBytes;
begin
  SetLength(Result, 4);
  Result[0] := Byte(Cardinal(FHash) shr 24);
  Result[1] := Byte(Cardinal(FHash) shr 16);
  Result[2] := Byte(Cardinal(FHash) shr 8);
  Result[3] := Byte(FHash);
end;

function THashBobJenkins.HashAsInteger: Integer;
begin
  Result := FHash;
end;

function THashBobJenkins.HashAsString: string;
begin
  Result := THash.DigestAsString(HashAsBytes);
end;

class function THashBobJenkins.GetHashBytes(const AData: string): TBytes;
var
  Hash: THashBobJenkins;
begin
  Hash := THashBobJenkins.Create;
  Hash.Update(AData);
  Result := Hash.HashAsBytes;
end;

class function THashBobJenkins.GetHashString(const AString: string): string;
begin
  Result := THash.DigestAsString(GetHashBytes(AString));
end;

{ A string's UTF-16 characters, as Delphi's comparers hash it. }
class function THashBobJenkins.GetHashValue(const AData: string): Integer;
begin
  if AData = '' then
    Result := HashLittle(nil, 0, 0)
  else
    Result := HashLittle(PByte(PChar(AData)), Length(AData) * SizeOf(Char), 0);
end;

class function THashBobJenkins.GetHashValue(const AData; ALength: Integer; AInitialValue: Integer): Integer;
begin
  Result := HashLittle(@AData, ALength, AInitialValue);
end;

end.
