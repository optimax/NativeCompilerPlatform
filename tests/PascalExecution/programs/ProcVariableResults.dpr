program ProcVariableResults;

{$APPTYPE CONSOLE}

{ A procedural variable of a function without parameters read where a value of its result's type is taken, as dcc64 37.0
  reads it (TO-DO-PAS "Native Pascal: A Function's Procedural Variable Read as Its Result"): an untyped Pointer assigned
  from a plain, stdcall, method and reference variable (P := KbdLayerDescriptor of Vcl.Menus), an Integer and an
  expression, a Pointer parameter by value and const, a comparison with a Pointer, and a typecast to a type that is no
  procedural type, record or static array (Pointer(F), NativeUInt(F), PInteger(F)^, Integer(G), Int64(G)) call it; a
  procedural parameter, an untyped const parameter, another procedural variable, Assigned, a typecast to another
  procedural type and TMethod(M) take the variable itself. Calls counts the calls. The output is dcc64's. }

uses SysUtils;

type
  TGetPtr = function: Pointer;
  TGetPtr2 = function: Pointer;
  TGetPtrStd = function: Pointer stdcall;
  TGetInt = function: Integer;
  TGetInt64 = function: Int64;
  TGetPtrObj = function: Pointer of object;
  TGetIntObj = function: Integer of object;
  TGetPtrRef = reference to function: Pointer;

  THolder = class
    function Get: Integer;
    function GetP: Pointer;
  end;

var
  Calls: Integer;
  Data: Integer = 7;

function GetData: Pointer;
begin
  Inc(Calls);
  Result := @Data;
end;

function GetDataStd: Pointer; stdcall;
begin
  Inc(Calls);
  Result := @Data;
end;

function GetSeven: Integer;
begin
  Inc(Calls);
  Result := 7;
end;

function GetBig: Int64;
begin
  Inc(Calls);
  Result := 70000000000;
end;

function THolder.Get: Integer;
begin
  Inc(Calls);
  Result := 9;
end;

function THolder.GetP: Pointer;
begin
  Inc(Calls);
  Result := @Data;
end;

procedure Take(P: Pointer);
begin
  Writeln('take ', P = @Data);
end;

procedure TakeConst(const P: Pointer);
begin
  Writeln('takeconst ', P = @Data);
end;

procedure TakeProc(F: TGetPtr);
begin
  Writeln('takeproc ', Assigned(F));
end;

procedure TakeUntyped(const X);
begin
  Writeln('untyped');
end;

var
  F: TGetPtr;
  FS: TGetPtrStd;
  G: TGetInt;
  B: TGetInt64;
  M: TGetIntObj;
  MP: TGetPtrObj;
  R: TGetPtrRef;
  H: THolder;
  P: Pointer;
  U: NativeUInt;
  I: Integer;
  K: Int64;
  F2: TGetPtr;
  F3: TGetPtr2;
begin
  F := GetData;
  FS := GetDataStd;
  G := GetSeven;
  B := GetBig;
  H := THolder.Create;
  M := H.Get;
  MP := H.GetP;
  R := GetData;
  Calls := 0;
  P := F;
  Writeln('P := F ', P = @Data, ' ', Calls);
  P := FS;
  Writeln('P := FS ', P = @Data, ' ', Calls);
  P := MP;
  Writeln('P := MP ', P = @Data, ' ', Calls);
  P := R;
  Writeln('P := R ', P = @Data, ' ', Calls);
  I := G;
  Writeln('I := G ', I, ' ', Calls);
  I := G + 1;
  Writeln('G + 1 ', I, ' ', Calls);
  Take(F);
  Writeln(Calls);
  TakeConst(F);
  Writeln(Calls);
  TakeProc(F);
  Writeln(Calls);
  TakeUntyped(F);
  Writeln(Calls);
  F2 := F;
  Writeln('F2 := F ', Calls, ' ', Assigned(F2));
  Writeln('Assigned(F) ', Assigned(F), ' ', Calls);
  P := nil;
  Writeln('P = F ', P = F, ' ', Calls);
  Writeln('F() ', F() = @Data, ' ', Calls);
  P := Pointer(F);
  Writeln('Pointer(F) ', P = @Data, ' ', Calls);
  U := NativeUInt(F);
  Writeln('NativeUInt(F) ', U = NativeUInt(@Data), ' ', Calls);
  Writeln('PInteger(F)^ ', PInteger(F)^, ' ', Calls);
  I := Integer(G);
  Writeln('Integer(G) ', I, ' ', Calls);
  K := Int64(G);
  Writeln('Int64(G) ', K, ' ', Calls);
  K := Int64(B);
  Writeln('Int64(B) ', K, ' ', Calls);
  P := Pointer(MP);
  Writeln('Pointer(MP) ', P = @Data, ' ', Calls);
  F3 := TGetPtr2(F);
  Writeln('TGetPtr2(F) ', Calls, ' ', F3() = @Data, ' ', Calls);
  Writeln('TMethod(M).Data ', TMethod(M).Data = Pointer(H), ' ', Calls);
  H.Free;
end.

(* Output:
P := F TRUE 1
P := FS TRUE 2
P := MP TRUE 3
P := R TRUE 4
I := G 7 5
G + 1 8 6
take TRUE
7
takeconst TRUE
8
takeproc TRUE
8
untyped
8
F2 := F 8 TRUE
Assigned(F) TRUE 8
P = F FALSE 9
F() TRUE 10
Pointer(F) TRUE 11
NativeUInt(F) TRUE 12
PInteger(F)^ 7 13
Integer(G) 7 14
Int64(G) 7 15
Int64(B) 70000000000 16
Pointer(MP) TRUE 17
TGetPtr2(F) 17 TRUE 18
TMethod(M).Data TRUE 18
*)
