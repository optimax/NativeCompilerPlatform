program FlowTypeMembers;

{ A variable named only before a class var or a static method, or in SizeOf, High,
  Low or Length of a static array, is never used (H2164).
  (TO-DO-PAS "Native Pascal: H2077, H2164 and W1037 for Every Variable, as dcc64", its probes of dcc64 37.0.) }

{$APPTYPE CONSOLE}

type
  TRec = record
    class var X: Integer;
    Y: Integer;
    class function CF: Integer; static;
  end;
  TMyObj = class
    class var CV: Integer;
    class function CM: Integer;
  end;

class function TRec.CF: Integer; begin Result := 1; end;
class function TMyObj.CM: Integer; begin Result := 2; end;

procedure Q1; var R: TRec;
begin R.X := 1; end;

procedure Q2; var R: TRec;
begin WriteLn(R.CF); end;

procedure Q3; var O: TObject;
begin O := nil; WriteLn(O.ClassName); end;

procedure Q4; var O: TMyObj;
begin O := nil; O.CV := 2; end;

procedure Q5; var R: TRec;
begin WriteLn(SizeOf(R)); end;

procedure Q6; var A: array[0..3] of Integer;
begin WriteLn(Length(A), High(A)); end;

procedure Q8; var I: Integer;
begin WriteLn(SizeOf(I)); end;

procedure Q9; var I: Integer;
begin WriteLn(High(I)); end;

procedure Q10; var S: ShortString;
begin WriteLn(High(S)); end;

procedure Q12; var C: TMyObj;
begin WriteLn(C.CM); end;

procedure Q13; var C: TMyObj;
begin C := nil; WriteLn(C.CV); end;

procedure Q14; var R: TRec;
begin R.Y := 1; end;

procedure Q15; var I: Integer;
begin I := 5; WriteLn(SizeOf(I)); end;

procedure Q16; var I: Integer;
begin WriteLn(Low(I) + High(I)); I := 1; end;

procedure Q17; var C: TMyObj;
begin WriteLn(C.CV); end;

procedure Q18; var S: string;
begin WriteLn(Length(S)); end;

begin
end.
