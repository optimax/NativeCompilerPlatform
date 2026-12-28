program RecordClassMethodNotStatic;

{$APPTYPE CONSOLE}

// A record's or a record helper's class procedure or function without static, as dcc64 37.0 reports it (TO-DO-PAS "Native
// Pascal: E2037 for a static Method That Is No Class Method, E2398 for a Record's Class Method Without static"): E2398 once
// the method's directives are read, an error of the method's symbol at the start of its name's line, so that dcc64's rule
// for errors close together leaves it out after an error before it on that line (E2003 in its parameters, E2379 at
// virtual, another E2398) and leaves in an error after it more than 10 columns on. None for a class operator, a class
// constructor or destructor, a class var or property, a class helper's or a class's class method. The method is declared
// all the same, its implementation taken. dcc64's lines. Written for these checks.

type
  TR = record
  public
    class procedure C1;
    class function C2: Integer;
    class procedure C3; static;
    class procedure C4; inline;
    class procedure C5; overload;
    class procedure C5(A: Integer); overload;
    class operator Add(A, B: TR): TR;
    class constructor CC;
    class destructor CD;
    class var V1: Integer;
    class property P1: Integer read V1;
    class procedure C6(A: Missing1);
    class procedure C7; class procedure C8;
    class procedure C9; class procedure C10(A: Missing2); static;
    class procedure
      C11
      (A: Integer)
      ;
    class procedure C12; deprecated;
    class function C13: Integer; static; class function C14: Integer;
    class procedure C15; static; procedure C16;
    class procedure C17; virtual;
  end;
  TRH = record helper for TR
  public
    class procedure H1;
    class procedure H2; static;
  end;
  TIH = record helper for Integer
  public
    class function I1: Integer;
  end;
  TCH = class helper for TObject
  public
    class procedure CH1;
  end;
  TC = class
  public
    class procedure CC1;
  end;

class procedure TR.C1; begin end;
class function TR.C2: Integer; begin Result := 0; end;
class procedure TR.C3; begin end;
class procedure TR.C4; begin end;
class procedure TR.C5; begin end;
class procedure TR.C5(A: Integer); begin end;
class operator TR.Add(A, B: TR): TR; begin end;
class constructor TR.CC; begin end;
class destructor TR.CD; begin end;
class procedure TR.C7; begin end;
class procedure TR.C8; begin end;
class procedure TR.C9; begin end;
class procedure TR.C11(A: Integer); begin end;
class procedure TR.C12; begin end;
class function TR.C13: Integer; begin Result := 0; end;
class function TR.C14: Integer; begin Result := 0; end;
class procedure TR.C15; begin end;
procedure TR.C16; begin end;
class procedure TR.C17; begin end;
class procedure TRH.H1; begin end;
class procedure TRH.H2; begin end;
class function TIH.I1: Integer; begin Result := 0; end;
class procedure TCH.CH1; begin end;
class procedure TC.CC1; begin end;

begin
  TR.C1;
  WriteLn(TR.C2);
end.
