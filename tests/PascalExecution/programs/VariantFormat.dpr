program VariantFormat;

{ A variant in Format's array of const, as dcc64 37.0 formats it (TO-DO-PAS "Native Pascal: Format's %x of a Variant as
  dcc64's"): %s writes its text, as VarToStr writes it, with a width and a precision as a string's, Null's text '' whatever
  NullStrictConvert and NullAsStringValue are, a variant array an EVariantTypeCastError; %d, %u, %x, %e, %f, %g, %n, %m
  and %p take no variant, whatever it holds, and raise EConvertError, as the * of a width or a precision does. The output
  at the end is dcc64 37.0's. }

uses
  System.SysUtils, System.Variants;

const
  Specs: array[0..12] of string = ('%d', '%s', '%f', '%x', '%e', '%g', '%n', '%m', '%p', '%u', '%5.2f', '%.3d', '%8s');

procedure Probe(const Name: string; const V: Variant);
var
  I: Integer;
begin
  Write(Name, ' (', VarTypeAsText(VarType(V)), '):');
  for I := Low(Specs) to High(Specs) do
  begin
    Write(' ', Specs[I], '=');
    try
      Write('[', Format(Specs[I], [V]), ']');
    except
      on E: Exception do
        Write(E.ClassName);
    end;
  end;
  WriteLn;
end;

procedure Line(const Fmt: string; const Args: array of const);
begin
  try
    WriteLn(Fmt, ' -> [', Format(Fmt, Args), ']');
  except
    on E: Exception do
      WriteLn(Fmt, ' -> ', E.ClassName, ': ', E.Message);
  end;
end;

var
  I32: Integer;
  I64: Int64;
  D: Double;
  C: Currency;
  T: TDateTime;
  S: string;
  B: Boolean;
  W: WideString;
  O: OleVariant;
  V, N: Variant;
begin
  Probe('byte 7', 7);
  I32 := 300000;
  Probe('integer', I32);
  I32 := -5;
  Probe('negative', I32);
  I64 := 5000000000;
  Probe('int64', I64);
  D := 2.5;
  Probe('double', D);
  C := 12.34;
  Probe('currency', C);
  T := 45000.5;
  Probe('date', T);
  S := '42';
  Probe('string 42', S);
  S := 'abc';
  Probe('string abc', S);
  B := True;
  Probe('boolean', B);
  W := 'wide';
  Probe('olestr', W);
  Probe('null', Null);
  Probe('empty', Unassigned);
  O := 7;
  Probe('olevariant', O);
  V := 7;
  Line('%d %s', [V, V]);
  Line('%s %x', [V, V]);
  Line('%d %s %5.2f %x', [V, V, V, V]);
  Line('%*d', [V, 5]);
  Line('%.*f', [V, 2.5]);
  Line('%0:s %0:s', [V]);
  V := 'abcdef';
  Line('%.2s|%-8s|%8.3s', [V, V, V]);
  N := Null;
  Line('[%s]', [N]);
  NullAsStringValue := 'NULL';
  Line('null text [%s]', [N]);
  NullStrictConvert := False;
  Line('lenient null [%s]', [N]);
  NullAsStringValue := '';
  NullStrictConvert := True;
  Line('%s', [VarArrayOf([1, 2])]);
  Line('%s', [VarArrayCreate([0, 1], varInteger)]);
end.

(* Output:
byte 7 (Byte): %d=[EConvertError %s=[7] %f=[EConvertError %x=[EConvertError %e=[EConvertError %g=[EConvertError %n=[EConvertError %m=[EConvertError %p=[EConvertError %u=[EConvertError %5.2f=[EConvertError %.3d=[EConvertError %8s=[       7]
integer (Integer): %d=[EConvertError %s=[300000] %f=[EConvertError %x=[EConvertError %e=[EConvertError %g=[EConvertError %n=[EConvertError %m=[EConvertError %p=[EConvertError %u=[EConvertError %5.2f=[EConvertError %.3d=[EConvertError %8s=[  300000]
negative (Integer): %d=[EConvertError %s=[-5] %f=[EConvertError %x=[EConvertError %e=[EConvertError %g=[EConvertError %n=[EConvertError %m=[EConvertError %p=[EConvertError %u=[EConvertError %5.2f=[EConvertError %.3d=[EConvertError %8s=[      -5]
int64 (Int64): %d=[EConvertError %s=[5000000000] %f=[EConvertError %x=[EConvertError %e=[EConvertError %g=[EConvertError %n=[EConvertError %m=[EConvertError %p=[EConvertError %u=[EConvertError %5.2f=[EConvertError %.3d=[EConvertError %8s=[5000000000]
double (Double): %d=[EConvertError %s=[2.5] %f=[EConvertError %x=[EConvertError %e=[EConvertError %g=[EConvertError %n=[EConvertError %m=[EConvertError %p=[EConvertError %u=[EConvertError %5.2f=[EConvertError %.3d=[EConvertError %8s=[     2.5]
currency (Currency): %d=[EConvertError %s=[12.34] %f=[EConvertError %x=[EConvertError %e=[EConvertError %g=[EConvertError %n=[EConvertError %m=[EConvertError %p=[EConvertError %u=[EConvertError %5.2f=[EConvertError %.3d=[EConvertError %8s=[   12.34]
date (Date): %d=[EConvertError %s=[3/15/2023 12:00:00 PM] %f=[EConvertError %x=[EConvertError %e=[EConvertError %g=[EConvertError %n=[EConvertError %m=[EConvertError %p=[EConvertError %u=[EConvertError %5.2f=[EConvertError %.3d=[EConvertError %8s=[3/15/2023 12:00:00 PM]
string 42 (UnicodeString): %d=[EConvertError %s=[42] %f=[EConvertError %x=[EConvertError %e=[EConvertError %g=[EConvertError %n=[EConvertError %m=[EConvertError %p=[EConvertError %u=[EConvertError %5.2f=[EConvertError %.3d=[EConvertError %8s=[      42]
string abc (UnicodeString): %d=[EConvertError %s=[abc] %f=[EConvertError %x=[EConvertError %e=[EConvertError %g=[EConvertError %n=[EConvertError %m=[EConvertError %p=[EConvertError %u=[EConvertError %5.2f=[EConvertError %.3d=[EConvertError %8s=[     abc]
boolean (Boolean): %d=[EConvertError %s=[True] %f=[EConvertError %x=[EConvertError %e=[EConvertError %g=[EConvertError %n=[EConvertError %m=[EConvertError %p=[EConvertError %u=[EConvertError %5.2f=[EConvertError %.3d=[EConvertError %8s=[    True]
olestr (OleStr): %d=[EConvertError %s=[wide] %f=[EConvertError %x=[EConvertError %e=[EConvertError %g=[EConvertError %n=[EConvertError %m=[EConvertError %p=[EConvertError %u=[EConvertError %5.2f=[EConvertError %.3d=[EConvertError %8s=[    wide]
null (Null): %d=[EConvertError %s=[] %f=[EConvertError %x=[EConvertError %e=[EConvertError %g=[EConvertError %n=[EConvertError %m=[EConvertError %p=[EConvertError %u=[EConvertError %5.2f=[EConvertError %.3d=[EConvertError %8s=[        ]
empty (Empty): %d=[EConvertError %s=[] %f=[EConvertError %x=[EConvertError %e=[EConvertError %g=[EConvertError %n=[EConvertError %m=[EConvertError %p=[EConvertError %u=[EConvertError %5.2f=[EConvertError %.3d=[EConvertError %8s=[        ]
olevariant (Integer): %d=[EConvertError %s=[7] %f=[EConvertError %x=[EConvertError %e=[EConvertError %g=[EConvertError %n=[EConvertError %m=[EConvertError %p=[EConvertError %u=[EConvertError %5.2f=[EConvertError %.3d=[EConvertError %8s=[       7]
%d %s -> [%d %s -> EConvertError: Format '%d %s' invalid or incompatible with argument
%s %x -> [%s %x -> EConvertError: Format '%s %x' invalid or incompatible with argument
%d %s %5.2f %x -> [%d %s %5.2f %x -> EConvertError: Format '%d %s %5.2f %x' invalid or incompatible with argument
%*d -> [%*d -> EConvertError: Format '%*d' invalid or incompatible with argument
%.*f -> [%.*f -> EConvertError: Format '%.*f' invalid or incompatible with argument
%0:s %0:s -> [7 7]
%.2s|%-8s|%8.3s -> [ab|abcdef  |     abc]
[%s] -> [[]]
null text [%s] -> [null text []]
lenient null [%s] -> [lenient null []]
%s -> [%s -> EVariantTypeCastError: Could not convert variant of type (Array Variant) into type (OleStr)
%s -> [%s -> EVariantTypeCastError: Could not convert variant of type (Array Integer) into type (OleStr)
*)
