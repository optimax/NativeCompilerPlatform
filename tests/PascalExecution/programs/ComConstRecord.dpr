program ComConstRecord;

{ A COM method's const record of more than 8 bytes holding nothing counted, the caller's variable as dcc64 37.0 passes
  it (TO-DO-PAS "Native Pascal: A COM Method's const Record of 16 Bytes as the Caller's Variable"): its address the
  variable's, so that what the method writes through it reaches the variable; one of 8 bytes or less a copy. }

{$APPTYPE CONSOLE}

uses
  System.SysUtils;

type
  TRec16 = record
    A, B: Int64;
  end;

  TRec8 = record
    A, B: Integer;
  end;

  PRec16 = ^TRec16;
  PRec8 = ^TRec8;

  IWriter = interface(IUnknown)
    ['{9C4D5E6F-4444-4555-8666-C77788889999}']
    procedure Put16(const R: TRec16); stdcall;
    procedure Put8(const R: TRec8); stdcall;
    procedure Safe16(const R: TRec16); safecall;
  end;

  TWriter = class(TInterfacedObject, IWriter)
    procedure Put16(const R: TRec16); stdcall;
    procedure Put8(const R: TRec8); stdcall;
    procedure Safe16(const R: TRec16); safecall;
  end;

var
  Expected: Pointer;

procedure TWriter.Put16(const R: TRec16);
begin
  WriteLn('put16 same ', Pointer(@R) = Expected, ' ', R.A, ' ', R.B);
  PRec16(@R)^.A := 99;
end;

procedure TWriter.Put8(const R: TRec8);
begin
  WriteLn('put8 same ', Pointer(@R) = Expected, ' ', R.A, ' ', R.B);
  PRec8(@R)^.A := 98;
end;

procedure TWriter.Safe16(const R: TRec16);
begin
  WriteLn('safe16 same ', Pointer(@R) = Expected, ' ', R.A);
  PRec16(@R)^.B := 97;
end;

var
  W: IWriter;
  G16: TRec16;
  G8: TRec8;
begin
  W := TWriter.Create;
  G16.A := 1;
  G16.B := 2;
  Expected := @G16;
  W.Put16(G16);
  WriteLn('after put16 ', G16.A);
  G8.A := 3;
  G8.B := 4;
  Expected := @G8;
  W.Put8(G8);
  WriteLn('after put8 ', G8.A);
  Expected := @G16;
  W.Safe16(G16);
  WriteLn('after safe16 ', G16.B);
  W := nil;
end.

(* Output:
put16 same TRUE 1 2
after put16 99
put8 same FALSE 3 4
after put8 3
safe16 same TRUE 99
after safe16 97
*)
