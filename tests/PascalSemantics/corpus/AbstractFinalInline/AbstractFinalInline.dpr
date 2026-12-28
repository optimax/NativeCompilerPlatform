program AbstractFinalInline;
{ abstract and final together on a virtual method, and inline on a virtual one (TO-DO-PAS "Native Pascal: abstract and
  final Together, inline With virtual"), on dcc64 37.0's lines and with its codes: final after abstract on a virtual,
  dynamic or overriding method is E2371 at final, on a method that is not virtual E2167 and E2351 instead (E2351 left
  out 10 columns after E2167 on its line); inline on a virtual, dynamic, overriding or message method is E2425, an error
  of the method's symbol at the line of the method's name; in a class, an object type and a helper. inline before
  virtual is not taken (E2169 at virtual). A helper's abstract method waits for a body all the same (E2065), virtual or
  not. A record helper's virtual, dynamic or message is E2598, its directives ending there as a record's: the next one
  begins a field, E2029 'END' expected at its semicolon, inline taken silently. Written for these checks. }

{$APPTYPE CONSOLE}

type
  TBase = class
    procedure O1; virtual;
    procedure O2; virtual;
    procedure O3; virtual;
  end;

  TC = class(TBase)
    procedure AF; virtual; abstract; final;
    procedure DAF; dynamic; abstract; final;
    procedure O1; override; abstract; final;
    procedure NAF; abstract; final;
    procedure VI; virtual; inline;
    procedure DI; dynamic; inline;
    procedure O2; override; inline;
    procedure MI(var M); message 1; inline;
    procedure VSI; virtual;
      stdcall;
      inline;
    class procedure CVI; virtual; inline;
    procedure O3; override; inline; final;
    procedure IV; inline;
      virtual;
    X: Integer;
  end;

  TR = record
    procedure IF1; inline; final;
    procedure AFR; abstract; final;
  end;

  TObj = object
    procedure AF; virtual; abstract; final;
    procedure VI; virtual; inline;
  end;

  THelper = class helper for TBase
    procedure HVI; virtual; inline;
    procedure HAF; virtual; abstract; final;
    procedure HA; virtual; abstract;
  end;

  TRec = record
  end;

  TRecHelper = record helper for TRec
    procedure RA; virtual; abstract;
    procedure RD; dynamic;
    procedure RM(var M); message 2; inline;
  end;

procedure TBase.O1; begin end;
procedure TBase.O2; begin end;
procedure TBase.O3; begin end;

procedure TC.VI; begin end;
procedure TC.DI; begin end;
procedure TC.O2; begin end;
procedure TC.MI(var M); begin end;
procedure TC.VSI; begin end;
class procedure TC.CVI; begin end;
procedure TC.O3; begin end;
procedure TC.IV; begin end;

procedure TR.IF1; begin end;

procedure TObj.VI; begin end;

procedure THelper.HVI; begin end;

procedure TRecHelper.RD; begin end;
procedure TRecHelper.RM(var M); begin end;

begin
end.
