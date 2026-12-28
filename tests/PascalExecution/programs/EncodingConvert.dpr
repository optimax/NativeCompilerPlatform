program EncodingConvert;
{ System.SysUtils' TEncoding.Convert, as dcc64 37.0's (TO-DO-PAS "Compile VCL: The VCL's Errors in npas's Binding",
  Vcl.ComCtrls' TEncoding.Convert of a part of the bytes): from one encoding to another, of all the bytes and of a part,
  of a TBytes and of an open array, an empty part, and the parts out of bounds refused with GetString's EEncodingError. }
{$APPTYPE CONSOLE}

uses
  System.SysUtils;

procedure ShowBytes(const Name: string; const B: TBytes);
var
  I: Integer;
begin
  Write(Name, ' ', Length(B), ':');
  for I := 0 to High(B) do Write(' ', B[I]);
  WriteLn;
end;

procedure TryConvert(const Name: string; const B: TBytes; StartIndex, Count: Integer);
begin
  try
    ShowBytes(Name, TEncoding.Convert(TEncoding.ANSI, TEncoding.Unicode, B, StartIndex, Count));
  except
    on E: Exception do WriteLn(Name, ' ', E.ClassName, ': ', E.Message);
  end;
end;

procedure TryConvertOpen(const Name: string; const B: array of Byte; StartIndex, Count: Integer);
begin
  try
    ShowBytes(Name, TEncoding.Convert(TEncoding.UTF8, TEncoding.Unicode, B, StartIndex, Count));
  except
    on E: Exception do WriteLn(Name, ' ', E.ClassName, ': ', E.Message);
  end;
end;

var
  B: TBytes;
begin
  B := TEncoding.ANSI.GetBytes('abcd');
  TryConvert('1,2', B, 1, 2);
  TryConvert('0,4', B, 0, 4);
  TryConvert('4,0', B, 4, 0);
  TryConvert('2,0', B, 2, 0);
  TryConvert('5,1', B, 5, 1);
  TryConvert('-1,2', B, -1, 2);
  TryConvert('0,10', B, 0, 10);
  TryConvert('1,-1', B, 1, -1);
  TryConvertOpen('open 1,1', [65, 66, 67], 1, 1);
  ShowBytes('open all', TEncoding.Convert(TEncoding.UTF8, TEncoding.Unicode, [65, 66]));
  ShowBytes('all', TEncoding.Convert(TEncoding.Unicode, TEncoding.UTF8, TEncoding.Unicode.GetBytes('x' + #$E9)));
  ShowBytes('UTF-8 part', TEncoding.Convert(TEncoding.UTF8, TEncoding.Unicode, TEncoding.UTF8.GetBytes('a' + #$E9 + 'b'), 1, 2));
end.

(* Output:
1,2 4: 98 0 99 0
0,4 8: 97 0 98 0 99 0 100 0
4,0 0:
2,0 0:
5,1 EEncodingError: Invalid count (1)
-1,2 EEncodingError: Start index out of bounds (-1)
0,10 EEncodingError: Invalid count (10)
1,-1 EEncodingError: Invalid count (-1)
open 1,1 2: 66 0
open all 4: 65 0 66 0
all 3: 120 195 169
UTF-8 part 2: 233 0
*)
