unit System.Masks;

{ Delphi 13's System.Masks (TO-DO-PAS "Native Pascal: System.Masks as Delphi 13's"): TMask and MatchesMask, which match
  a file name against a mask, written for Native Pascal from the unit's interface and dcc64 37.0's behaviour: nothing in
  it is copied from Delphi's run-time library.

  A mask is read into states, each taking one character of the name: a character, ? (any one), a set in brackets, and
  the end of the mask, which takes the name's end. A * makes the next state skip to the first place where it and the
  states after it match; a ? right after a * (or after a * and ?s) is dropped, as Delphi 13's drops it, so that *? is *.
  At most 30 states skip: Create raises EMaskException at the 31st's last character, once the whole mask is read. A set
  is characters and ranges, ! first negating it: - after a character is a range from it to the character after the -,
  whatever that is (] or the #0 past the mask's end too), and the greater of the two starts a range that a - after it
  makes; a range whose end is below its start takes nothing more; a - or a ] first raises EMaskException at its place,
  a set left open at the place past where the mask ends. A set keeps each character's low byte, as Delphi 13's set of
  Char does, and takes no name's character beyond #$FF. Without CaseSensitive, ASCII's small letters are taken as
  capitals in the mask and the name, and no other character changes. Delphi 13's reads the mask and the name through
  pointers: a #0 ends the mask where a state would start, but is a range's end, and a set takes the name's #0 where it
  has it (a negated set takes its end), the name read on past its end. Native Pascal's reads #0s past a string's end,
  where Delphi's reads whatever memory follows. }

interface

uses
  System.SysUtils;

type
  EMaskException = class(Exception);

  TMask = class
  private type
    TByteSet = set of Byte;
    TMaskKind = (mkLiteral, mkAny, mkSet, mkEnd);
    TMaskState = record
      Kind: TMaskKind;
      SkipTo: Boolean;
      Negate: Boolean;
      Literal: Char;
      CharSet: TByteSet;
    end;
    TFailures = array of Boolean;
  private
    FCaseSensitive: Boolean;
    FMaskStates: array of TMaskState;
    FSkipCount: Integer;
    FTooManyAt: Integer;
    function Folded(C: Char): Char;
    procedure ReadSet(const Mask: string; var Index: Integer; var State: TMaskState);
    function Takes(const State: TMaskState; C: Char): Boolean;
    function MatchesFrom(const Filename: string; Index, Position: Integer; var Failed: TFailures): Boolean;
  protected
    function InitMaskStates(const Mask: string): Integer;
    procedure DoneMaskStates;
    function MatchesMaskStates(const Filename: string): Boolean;
  public
    constructor Create(const MaskValue: string; CaseSensitive: Boolean = False);
    destructor Destroy; override;
    function Matches(const Filename: string): Boolean;
  end;

function MatchesMask(const Filename, Mask: string; CaseSensitive: Boolean): Boolean; overload;
function MatchesMask(const Filename, Mask: string): Boolean; overload; inline;

implementation

uses
  System.RTLConsts;

const
  MaxSkips = 30;

{ The character at a place of a string, #0 past its end. }
function CharAt(const S: string; Index: Integer): Char;
begin
  if Index <= Length(S) then
    Result := S[Index]
  else
    Result := #0;
end;

{ A character as a mask without case takes it: ASCII's small letters capitals, any other character itself. }
function Fold(C: Char): Char;
begin
  if (C >= 'a') and (C <= 'z') then
    Result := Char(Ord(C) - 32)
  else
    Result := C;
end;

constructor TMask.Create(const MaskValue: string; CaseSensitive: Boolean);
begin
  inherited Create;
  FCaseSensitive := CaseSensitive;
  InitMaskStates(MaskValue);
  if FTooManyAt > 0 then
    raise EMaskException.CreateFmt(SInvalidMask, [MaskValue, FTooManyAt]);
end;

destructor TMask.Destroy;
begin
  DoneMaskStates;
  inherited;
end;

function TMask.Folded(C: Char): Char;
begin
  if FCaseSensitive then
    Result := C
  else
    Result := Fold(C);
end;

{ The set at Index (its [) read into State, Index then at its ]. }
procedure TMask.ReadSet(const Mask: string; var Index: Integer; var State: TMaskState);
var
  C, Last, High: Char;
  Code: Integer;
  Started: Boolean;
begin
  Inc(Index);
  if CharAt(Mask, Index) = '!' then
  begin
    State.Negate := True;
    Inc(Index);
  end;
  Started := False;
  Last := #0;
  repeat
    C := CharAt(Mask, Index);
    if (C = #0) or (((C = ']') or (C = '-')) and not Started) then
      raise EMaskException.CreateFmt(SInvalidMask, [Mask, Index]);
    if C = ']' then
      Exit;
    if C = '-' then
    begin
      Inc(Index);
      High := Folded(CharAt(Mask, Index));
      if Ord(High) - Ord(Last) >= 255 then
        State.CharSet := [0..255]
      else
        for Code := Ord(Last) to Ord(High) do
          Include(State.CharSet, Byte(Code and $FF));
      if High > Last then
        Last := High;
    end
    else
    begin
      Last := Folded(C);
      Include(State.CharSet, Byte(Ord(Last) and $FF));
      Started := True;
    end;
    Inc(Index);
  until False;
end;

{ The mask read into its states, which it gives the number of (the end's among them), raising EMaskException for a set
  it cannot read; FTooManyAt is the place of the 31st state that skips, if any, which Create refuses. }
function TMask.InitMaskStates(const Mask: string): Integer;
var
  Index, Count, Skips: Integer;
  SkipTo: Boolean;
  C: Char;
  State: TMaskState;
begin
  SetLength(FMaskStates, 0);
  FSkipCount := 0;
  FTooManyAt := 0;
  Count := 0;
  Skips := 0;
  SkipTo := False;
  Index := 1;
  repeat
    C := CharAt(Mask, Index);
    if C = '*' then
      SkipTo := True
    else if (C <> '?') or not SkipTo then
    begin
      State.SkipTo := SkipTo;
      State.Negate := False;
      State.Literal := #0;
      State.CharSet := [];
      case C of
        #0:
          State.Kind := mkEnd;
        '?':
          State.Kind := mkAny;
        '[':
          begin
            State.Kind := mkSet;
            ReadSet(Mask, Index, State);
          end;
      else
        State.Kind := mkLiteral;
        State.Literal := Folded(C);
      end;
      if SkipTo then
      begin
        Inc(Skips);
        if (Skips > MaxSkips) and (FTooManyAt = 0) then
          FTooManyAt := Index;
      end;
      SkipTo := False;
      if Count = Length(FMaskStates) then
        SetLength(FMaskStates, Count * 2 + 4);
      FMaskStates[Count] := State;
      Inc(Count);
    end;
    Inc(Index);
  until C = #0;
  SetLength(FMaskStates, Count);
  FSkipCount := Skips;
  Result := Count;
end;

procedure TMask.DoneMaskStates;
begin
  SetLength(FMaskStates, 0);
  FSkipCount := 0;
end;

{ Whether a state takes a character of the name. }
function TMask.Takes(const State: TMaskState; C: Char): Boolean;
begin
  case State.Kind of
    mkEnd:
      Result := C = #0;
    mkAny:
      Result := C <> #0;
    mkLiteral:
      Result := Folded(C) = State.Literal;
  else
    C := Folded(C);
    Result := ((Ord(C) <= $FF) and (Byte(Ord(C)) in State.CharSet)) <> State.Negate;
  end;
end;

{ Whether the states from Index match the name from Position. A state that skips tries each place in turn, up to the
  first #0, which it tries too; where more than one state skips, Failed remembers the states and places that failed,
  so that a mask of many *s takes no time exponential in them (Delphi 13's does). }
function TMask.MatchesFrom(const Filename: string; Index, Position: Integer; var Failed: TFailures): Boolean;
var
  Place, Slot: Integer;
begin
  while not FMaskStates[Index].SkipTo do
  begin
    if not Takes(FMaskStates[Index], CharAt(Filename, Position)) then
      Exit(False);
    if FMaskStates[Index].Kind = mkEnd then
      Exit(True);
    Inc(Index);
    Inc(Position);
  end;
  Slot := -1;
  if Length(Failed) > 0 then
  begin
    Slot := Index * (Length(Filename) + Length(FMaskStates) + 2) + Position;
    if Failed[Slot] then
      Exit(False);
  end;
  Place := Position;
  repeat
    if Takes(FMaskStates[Index], CharAt(Filename, Place)) then
      if (FMaskStates[Index].Kind = mkEnd) or MatchesFrom(Filename, Index + 1, Place + 1, Failed) then
        Exit(True);
    if CharAt(Filename, Place) = #0 then
      Break;
    Inc(Place);
  until False;
  if Slot >= 0 then
    Failed[Slot] := True;
  Result := False;
end;

function TMask.MatchesMaskStates(const Filename: string): Boolean;
var
  Failed: TFailures;
begin
  if Length(FMaskStates) = 0 then
    Exit(False);
  if FSkipCount > 1 then
    SetLength(Failed, Length(FMaskStates) * (Length(Filename) + Length(FMaskStates) + 2));
  Result := MatchesFrom(Filename, 0, 1, Failed);
end;

function TMask.Matches(const Filename: string): Boolean;
begin
  Result := MatchesMaskStates(Filename);
end;

function MatchesMask(const Filename, Mask: string; CaseSensitive: Boolean): Boolean;
var
  M: TMask;
begin
  M := TMask.Create(Mask, CaseSensitive);
  try
    Result := M.Matches(Filename);
  finally
    M.Free;
  end;
end;

function MatchesMask(const Filename, Mask: string): Boolean;
begin
  Result := MatchesMask(Filename, Mask, False);
end;

end.
