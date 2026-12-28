program ClassDirectivesWithoutVirtual;
{ abstract, final, static and message on a class's, a record's and a helper's method that does not take them (TO-DO-PAS
  "Native Pascal: abstract, final, static and message Without virtual in Class and Record Methods"), on dcc64 37.0's
  lines and with its codes, as on an object type's. abstract and final want a virtual, dynamic or overriding method
  (E2167, E2351 at the directive; a message method is none). static wants a class method that is not virtual, dynamic,
  overriding or a message method (E2376): once on a method that is no class method, once more on one that is any of
  these too. message wants a procedure of one var or out parameter that is no class method (E2138 at message). E2376
  is an error of the method's symbol, at the line of the method's name. An abstract method that is not virtual is
  abstract all the same (E2136 at its body), and waits for a body (E2065), unless its type or an ancestor declares a
  virtual, dynamic, overriding or message method abstract (TC's MA, TD's VA); the methods given static wait for one too.
  Written for these checks. }

{$APPTYPE CONSOLE}

type
  TBase = class
    procedure V; virtual;
  end;

  TC = class(TBase)
    procedure A1; abstract;
    procedure F1; final;
    procedure S1; static;
    procedure M1; message 5;
    procedure M2(var Msg); message 6;
    class procedure CA; abstract;
    class procedure CF; final;
    class procedure CS; static;
    class procedure CM(var Msg); message 7;
    constructor CrA; abstract;
    constructor CrF; final;
    constructor CrM(var Msg); message 8;
    destructor DA; abstract;
    class procedure CV; virtual; static;
    procedure VS; virtual; static;
    function FM(var Msg): Integer; message 9;
    procedure MO(out Msg); message 10;
    procedure MC(const Msg); message 11;
    procedure M2P(var A, B); message 12;
    procedure MS(var Msg); message 13; static;
    procedure MA(var Msg); message 14; abstract;
    procedure MF(var Msg); message 15; final;
    procedure V; override; static;
  end;

  TR = record
    procedure A1; abstract;
    procedure F1; final;
    procedure S1; static;
    class procedure CS; static;
    class procedure CA; static; abstract;
    class procedure CF; static; final;
    procedure IA; inline; abstract;
  end;

  THelper = class helper for TBase
    procedure HA; abstract;
    procedure HF; final;
    procedure HS; static;
    procedure HM; message 15;
    procedure HV; virtual; static;
  end;

  TD = class
    procedure A2; abstract;
    procedure VA; virtual; abstract;
  end;

  TF = class
    procedure A4; abstract;
    class procedure CA4; abstract;
  end;

  TE = class(TD)
    procedure A3; abstract;
  end;

procedure TBase.V; begin end;
procedure TF.A4; begin end;

procedure TC.A1; begin end;
procedure TC.F1; begin end;
procedure TC.M1; begin end;
procedure TC.M2(var Msg); begin end;
class procedure TC.CF; begin end;
class procedure TC.CS; begin end;
class procedure TC.CM(var Msg); begin end;
constructor TC.CrF; begin end;
constructor TC.CrM(var Msg); begin end;
class procedure TC.CV; begin end;
function TC.FM(var Msg): Integer; begin Result := 0 end;
procedure TC.MO(out Msg); begin end;
procedure TC.MC(const Msg); begin end;
procedure TC.M2P(var A, B); begin end;
procedure TC.MF(var Msg); begin end;

procedure TR.F1; begin end;
class procedure TR.CS; begin end;
class procedure TR.CF; begin end;

procedure THelper.HF; begin end;
procedure THelper.HM; begin end;

begin
end.
