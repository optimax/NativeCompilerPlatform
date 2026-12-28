program AddressOfAddressHints;
{ @@ as dcc64 37.0 takes it (TO-DO-PAS "Native Pascal: @@ of a Routine's Name, as dcc64"): of a place of a procedural type
  that is no method reference (a parameter, a typed constant, a field, an element, P^, Result) the address of its place;
  SizeOf(@@PF) and SizeOf(@I) take a variable's address, nothing hinted of PF or I, and SizeOf(@PG) of a procedural
  variable does not, H2077 of PG. Written for these checks; dcc64 37.0's lines. }
{$APPTYPE CONSOLE}

type
  TF = function: Integer;
  PTF = ^TF;
  TObj = class
    FF: TF;
  end;

function F0: Integer;
begin
  Result := 1;
end;

const
  CF: TF = F0;

procedure Places(PF: TF);
var
  P: Pointer;
  O: TObj;
  A: array[0..1] of TF;
  PP: PTF;
begin
  O := nil;
  A[0] := nil;
  PP := nil;
  P := @@PF;
  WriteLn(P = nil);
  P := @@CF;
  WriteLn(P = nil);
  P := @@O.FF;
  WriteLn(P = nil);
  P := @@A[0];
  WriteLn(P = nil);
  P := @@PP^;
  WriteLn(P = nil);
end;

function Own: TF;
var
  P: Pointer;
begin
  Result := nil;
  P := @@Result;
  WriteLn(P = nil);
end;

procedure Sizes;
var
  PF, PG: TF;
  I: Integer;
begin
  PF := F0;
  PG := F0;
  I := 1;
  WriteLn(SizeOf(@@PF), SizeOf(@I), SizeOf(@PG));
end;

begin
  Places(nil);
  Own;
  Sizes;
end.
