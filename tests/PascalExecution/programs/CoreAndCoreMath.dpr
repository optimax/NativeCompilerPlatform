program CoreAndCoreMath;
{ A program that joins the native core and calls System's Sin and Exp (Documents\architecture\core-math-library-v1-draft.md,
  section 10, items 1 to 3 and the paragraph after its items): its uses clause names the core's namespace System (uses
  NativeCore.System, for System.&Object), so the build joins the core, whose code calls the correctly rounded math library,
  CoreMath.nlib, which npas takes, by the hash the core records, from the core's cache folder, as PascalExecution's builds
  do, and joins once, before the core; and Sin and Exp are that library's functions too, cr_sin and cr_exp, the code the
  core's Math.Sin and Math.Exp run. Each Double's bits are CORE-MATH's. The platform's rules, which dcc64 has no counterpart
  of. }

{$APPTYPE CONSOLE}

uses
  SysUtils, NativeCore.System;

type
  TB64 = record
    case Integer of
      0: (D: Double);
      1: (U: UInt64);
  end;

function Bits(const D: Double): string;
var
  B: TB64;
begin
  B.D := D;
  Result := IntToHex(B.U, 16);
end;

var
  O: System.&Object;
begin
  O := 'joined';
  WriteLn(Assigned(O));
  WriteLn('Sin Exp ', Bits(Sin(0.5)), ' ', Bits(Exp(0.5)));
  WriteLn('Sin Exp ', Bits(Sin(-2.5)), ' ', Bits(Exp(-2.5)));
end.

(* Output:
TRUE
Sin Exp 3FDEAEE8744B05F0 3FFA61298E1E069C
Sin Exp BFE326AF0DCFCAB1 3FB50385C094F425
*)
