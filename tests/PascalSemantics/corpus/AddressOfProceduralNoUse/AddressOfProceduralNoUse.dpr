program AddressOfProceduralNoUse;
{ @ of a procedural variable and a property read from a field, as dcc64 37.0 follows them (TO-DO-PAS "Native Pascal: @ of
  a System Routine or a Type and @ as No Use, as dcc64"): @PF, Addr(PF) and Pointer(@PF) of a procedural variable read
  the code it holds, so that an unread P := @PF leaves PF := F0 before it unread too (H2077 of both), and @PF before PF
  is given a value is W1036; @@PF takes PF's own place, nothing hinted of PF; a property read from a field is read as
  the field, no call, so that an unread X := O.PF, P := @@O.PF, P := @O.PF or P := Addr(O.PF) leaves O := TC.Create
  unread (H2077 of O), but not one of a property read by a method. Written for these checks; dcc64 37.0's lines. }
{$APPTYPE CONSOLE}

type
  TF = function: Integer;
  TC = class
  private
    FPF: TF;
    FI: Integer;
    function GetPF: TF;
  public
    property PF: TF read FPF write FPF;
    property GPF: TF read GetPF;
    property I: Integer read FI;
  end;

function TC.GetPF: TF;
begin
  Result := FPF;
end;

function F0: Integer;
begin
  Result := 0;
end;

procedure CodeUnread;
var
  PF: TF;
  P: Pointer;
begin
  PF := F0;
  P := @PF;
end;

procedure AddrUnread;
var
  PF: TF;
  P: Pointer;
begin
  PF := F0;
  P := Addr(PF);
end;

procedure CastUnread;
var
  PF: TF;
  P: Pointer;
begin
  PF := F0;
  P := Pointer(@PF);
end;

procedure PlaceUnread;
var
  PF: TF;
  P: Pointer;
begin
  PF := F0;
  P := @@PF;
end;

procedure CodeBeforeValue;
var
  PF: TF;
  P: Pointer;
begin
  P := @PF;
  WriteLn(P = nil);
end;

procedure CodeRead;
var
  PF: TF;
  P: Pointer;
begin
  PF := F0;
  P := @PF;
  WriteLn(P = nil);
  PF := F0;
  if @PF = nil then WriteLn('nil');
end;

procedure PropertyUnread;
var
  O: TC;
  X: TF;
begin
  O := TC.Create;
  X := O.PF;
end;

procedure IntegerPropertyUnread;
var
  O: TC;
  J: Integer;
begin
  O := TC.Create;
  J := O.I;
end;

procedure PropertyPlaceUnread;
var
  O: TC;
  P: Pointer;
begin
  O := TC.Create;
  P := @@O.PF;
end;

procedure PropertyCodeUnread;
var
  O: TC;
  P: Pointer;
begin
  O := TC.Create;
  P := @O.PF;
end;

procedure PropertyAddrUnread;
var
  O: TC;
  P: Pointer;
begin
  O := TC.Create;
  P := Addr(O.PF);
end;

procedure IntegerPropertyAddressUnread;
var
  O: TC;
  P: Pointer;
begin
  O := TC.Create;
  P := @O.I;
end;

procedure MethodPropertyUnread;
var
  O: TC;
  X: TF;
begin
  O := TC.Create;
  X := O.GPF;
end;

procedure MethodPropertyCodeUnread;
var
  O: TC;
  P: Pointer;
begin
  O := TC.Create;
  P := @O.GPF;
end;

procedure PropertyRead;
var
  O: TC;
  P: Pointer;
begin
  O := TC.Create;
  P := @@O.PF;
  WriteLn(P = nil);
  P := @O.PF;
  WriteLn(P = nil);
end;

procedure PropertyBeforeValue;
var
  O: TC;
  P: Pointer;
begin
  P := @O.PF;
  WriteLn(P = nil);
end;

begin
  CodeUnread;
  AddrUnread;
  CastUnread;
  PlaceUnread;
  CodeBeforeValue;
  CodeRead;
  PropertyUnread;
  IntegerPropertyUnread;
  PropertyPlaceUnread;
  PropertyCodeUnread;
  PropertyAddrUnread;
  IntegerPropertyAddressUnread;
  MethodPropertyUnread;
  MethodPropertyCodeUnread;
  PropertyRead;
  PropertyBeforeValue;
  WriteLn(F0);
end.
