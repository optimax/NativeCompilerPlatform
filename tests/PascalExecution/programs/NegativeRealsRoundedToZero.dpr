program NegativeRealsRoundedToZero;

{ A negative real rounded to 0, as dcc64 37.0 writes it (TO-DO-PAS "Native Pascal: Write of a Negative Real Rounded to
  Zero"): Write and Str, to the console, a string and a text file, write its sign in fixed notation (-0.0000001:0:4
  -0.0000, -0.4:0:0 -0), a Single's, an Extended's and a Currency's cut to 0 too (-0.0001:0:2 -0.00), but -0.0 has none
  (0.0000); SysUtils' FloatToStrF, Format's %f and FloatToStr write none (0.0000). }

{$APPTYPE CONSOLE}

uses
  SysUtils;

var
  X, Z, NZ: Double;
  F: Single;
  E: Extended;
  C: Currency;
  S: string;
  T: TextFile;
  Name: string;
  Line: string;
  K: Integer;

begin
  WriteLn('[', -0.0000001:0:4, '][', -0.00004:0:4, '][', -0.00005:0:4, '][', -0.00006:0:4, ']');
  WriteLn('[', -0.4:0:0, '][', -0.5:0:0, '][', -0.49999999999999994:0:0, '][', -0.001:0:2, '][', -0.005:0:2, ']');
  WriteLn('[', -0.0000001:10:4, '][', -0.3:5:0, '][', -0.0001:1:2, '][', -0.0001:2:2, ']');
  WriteLn('[', -1e-30:0:2, '][', -1e-34:0:3, '][', -1e-35:0:2, '][', -1e-40:0:2, ']');
  X := -1;
  for K := 1 to 8 do
  begin
    X := X / 10;
    Write('[', X:0:K - 1, ']');
  end;
  WriteLn;
  X := -1 / 3 * 1E-10;
  WriteLn('[', X:0:0, '][', X:0:5, '][', X:0:10, '][', X:0:11, '][', X:0:12, ']');
  { -0.0 }
  Z := 0;
  NZ := -Z;
  WriteLn('[', NZ:0:4, '][', NZ:0:0, '][', NZ:8:0, '][', NZ:8:2, '][', NZ, '][', NZ:12, ']');
  WriteLn('[', Z:0:4, '][', Z:8:2, '][', Z, ']');
  { Str }
  Str(-0.0000001:0:4, S);
  WriteLn('Str [', S, ']');
  Str(-0.0000001:9:3, S);
  WriteLn('Str [', S, ']');
  Str(-0.2:0:0, S);
  WriteLn('Str [', S, ']');
  Str(NZ:0:2, S);
  WriteLn('Str [', S, ']');
  { a text file }
  Name := 'NegativeRealsRoundedToZero.txt';
  AssignFile(T, Name);
  Rewrite(T);
  WriteLn(T, '[', -0.0000001:0:4, '][', -0.4:6:0, '][', NZ:0:2, ']');
  CloseFile(T);
  Reset(T);
  ReadLn(T, Line);
  CloseFile(T);
  DeleteFile(Name);
  WriteLn('File [', Line, ']');
  { Single, Extended, Currency }
  F := -0.0001;
  E := -0.0001;
  WriteLn('[', F:0:2, '][', E:0:2, '][', F:0:4, '][', E:0:4, ']');
  C := -0.0001;
  WriteLn('[', C:0:2, '][', C:0:0, '][', C:8:3, ']');
  C := -0.9999;
  WriteLn('[', C:0:0, '][', C:0:3, ']');
  { SysUtils writes no sign }
  WriteLn('FF [', FloatToStrF(-0.0000001, ffFixed, 15, 4), '][', FloatToStrF(NZ, ffFixed, 15, 4), '][', FloatToStrF(-0.00004, ffFixed, 15, 4), '][', FloatToStrF(-0.4, ffFixed, 15, 0), '][', FloatToStrF(-0.00005, ffFixed, 15, 4), ']');
  WriteLn('FM [', Format('%.4f', [-0.0000001]), '][', Format('%.4f', [NZ]), '][', Format('%.0f', [-0.4]), '][', Format('%8.2f', [-0.001]), '][', Format('%.2f', [-0.005]), ']');
  WriteLn('FS [', FloatToStr(NZ), '][', FloatToStr(-1e-30), '][', Format('%g', [NZ]), '][', FloatToStrF(NZ, ffGeneral, 15, 0), ']');
end.

(* Output:
[-0.0000][-0.0000][-0.0001][-0.0001]
[-0][-1][-0][-0.00][-0.01]
[   -0.0000][   -0][-0.00][-0.00]
[-0.00][-0.000][-1.0E-0035][-1.0E-0040]
[-0][-0.0][-0.00][-0.000][-0.0000][-0.00000][-0.000000][-0.0000000]
[-0][-0.00000][-0.0000000000][-0.00000000003][-0.000000000033]
[0.0000][0][       0][    0.00][ 0.00000000000000E+0000][ 0.000E+0000]
[0.0000][    0.00][ 0.00000000000000E+0000]
Str [-0.0000]
Str [   -0.000]
Str [-0]
Str [0.00]
File [[-0.0000][    -0][0.00]]
[-0.00][-0.00][-0.0001][-0.0001]
[-0.00][-0][  -0.000]
[-0][-0.999]
FF [0.0000][0.0000][0.0000][0][-0.0001]
FM [0.0000][0.0000][0][    0.00][-0.01]
FS [0][-1E-30][0][0]
*)
