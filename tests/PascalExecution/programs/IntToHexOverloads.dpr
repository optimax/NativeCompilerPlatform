program IntToHexOverloads;
{ System.SysUtils' IntToHex, Delphi 13's twelve overloads (TO-DO-PAS "Native Pascal: IntToHex's Overloads and the
  Registry's Root Keys Sign-Extended"): without Digits, as many digits as the argument's type has nibbles, the overload
  chosen by the argument as dcc64 chooses it (a variable's type, a subrange's size and sign, a constant's value: the
  smallest type that holds it, a typecast's type, an arithmetic expression's Integer); with Digits, at least that many, a
  negative Int32's 32 bits and a negative Int64's 64. dcc64 37.0 prints the same. }
{$APPTYPE CONSOLE}
uses
  SysUtils;
type
  TSmall = 0..200;
  TColorLike = -$7FFFFFFF - 1..$7FFFFFFF;
const
  Typed: Word = 300;
var
  S8: ShortInt; U8: Byte; S16: SmallInt; U16: Word; S32: Integer; U32: Cardinal; S64: Int64; U64: UInt64;
  SN: NativeInt; UN: NativeUInt; L: LongInt; LW: LongWord; Sm: TSmall; C: TColorLike; P: Pointer;
begin
  S8 := -2; U8 := 254; S16 := -3; U16 := 65533; S32 := -4; U32 := $FFFFFFFB; S64 := -5; U64 := UInt64(-6);
  SN := -7; UN := NativeUInt(-8); L := -9; LW := 10; Sm := 11; C := -12; P := Pointer($ABC);
  WriteLn('vars ', IntToHex(S8), ' ', IntToHex(U8), ' ', IntToHex(S16), ' ', IntToHex(U16), ' ', IntToHex(S32), ' ', IntToHex(U32), ' ',
    IntToHex(S64), ' ', IntToHex(U64), ' ', IntToHex(SN), ' ', IntToHex(UN), ' ', IntToHex(L), ' ', IntToHex(LW), ' ', IntToHex(Sm), ' ',
    IntToHex(C), ' ', IntToHex(Typed));
  WriteLn('literals ', IntToHex(5), ' ', IntToHex(-1), ' ', IntToHex(200), ' ', IntToHex(300), ' ', IntToHex(-200), ' ', IntToHex(70000), ' ',
    IntToHex($80000000), ' ', IntToHex(-$80000000), ' ', IntToHex($100000000), ' ', IntToHex($FFFFFFFFFFFFFFFF), ' ', IntToHex(High(Int64)));
  WriteLn('expressions ', IntToHex(U8 + 1), ' ', IntToHex(U8 * U8), ' ', IntToHex(S8 - 1), ' ', IntToHex(U32 + 1), ' ', IntToHex(U32 + U32), ' ',
    IntToHex(S64 + 1), ' ', IntToHex(Ord('A')), ' ', IntToHex(Ord(True)), ' ', IntToHex(NativeUInt(P)), ' ', IntToHex(Byte(-1)), ' ',
    IntToHex(Word(-1)), ' ', IntToHex(U16 shr 1), ' ', IntToHex(not U8));
  WriteLn('digits ', IntToHex(S8, 4), ' ', IntToHex(U8, 4), ' ', IntToHex(S16, 4), ' ', IntToHex(U16, 4), ' ', IntToHex(S32, 4), ' ',
    IntToHex(U32, 4), ' ', IntToHex(S64, 4), ' ', IntToHex(U64, 4), ' ', IntToHex(SN, 4), ' ', IntToHex(UN, 4), ' ', IntToHex(Sm, 4), ' ',
    IntToHex(C, 4));
  WriteLn('digit literals ', IntToHex(5, 1), ' ', IntToHex(-1, 2), ' ', IntToHex($80000000, 2), ' ', IntToHex(-$80000000, 2), ' ',
    IntToHex($100000000, 2), ' ', IntToHex($FFFFFFFFFFFFFFFF, 2), ' ', IntToHex(0, 0), ' ', IntToHex(255, 20), ' ', IntToHex(-1, 20));
end.

(* Output:
vars FE FE FFFD FFFD FFFFFFFC FFFFFFFB FFFFFFFFFFFFFFFB FFFFFFFFFFFFFFFA FFFFFFFFFFFFFFF9 FFFFFFFFFFFFFFF8 FFFFFFF7 0000000A 0B FFFFFFF4 012C
literals 05 FF C8 012C FF38 00011170 80000000 80000000 0000000100000000 FFFFFFFFFFFFFFFF 7FFFFFFFFFFFFFFF
expressions 000000FF 0000FC04 FFFFFFFD FFFFFFFC FFFFFFF6 FFFFFFFFFFFFFFFC 41 01 0000000000000ABC FF FFFF 00007FFE 01
digits FFFFFFFE 00FE FFFFFFFD FFFD FFFFFFFC FFFFFFFB FFFFFFFFFFFFFFFB FFFFFFFFFFFFFFFA FFFFFFFFFFFFFFF9 FFFFFFFFFFFFFFF8 000B FFFFFFF4
digit literals 5 FFFFFFFF 80000000 80000000 100000000 FFFFFFFFFFFFFFFF 0 000000000000000000FF 000000000000FFFFFFFF
*)
