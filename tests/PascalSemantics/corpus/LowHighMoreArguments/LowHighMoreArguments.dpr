program LowHighMoreArguments;

{ Low and High of more arguments as dcc64 37.0 checks and names them (TO-DO-PAS "Native Pascal: Low and High Typed and
  Checked as dcc64's"): High of a long string's type E2198 (AnsiString, WideString, UnicodeString, RawByteString, an
  alias of string), Low of one and High of a long string variable taken; of an interface, a class reference, a
  procedural value, a method reference, a PChar, a Currency, a class reference type, a procedural type, an interface
  type, a real type, a record type, Pointer and Variant E2008; of a static array of an integer index 'Integer', its
  index's 8 bytes too, of a Boolean, an enumeration or a character index by their types. Written for these checks. }

{$APPTYPE CONSOLE}

type
  TRec = record X: Integer; end;
  TStr = string;
  TObj = class end;
  TObjClass = class of TObj;
  TProc = procedure;
  TRef = reference to procedure;
  TA2 = array of array of Byte;
  TE = array[Boolean] of Byte;
  TBigIdx = array[5000000000..5000000001] of Byte;
  TColor = (Red, Green);
  TCI = array[TColor] of Byte;
  TChI = array['a'..'c'] of Byte;

var
  R: TRec;
  I: IInterface;
  CR: TObjClass;
  PR: TProc;
  RF: TRef;
  PC: PChar;
  RB: RawByteString;
  US: UnicodeString;
  Cu: Currency;
  A2: TA2;
  BI: TBigIdx;

begin
  R := High(AnsiString);
  R := High(WideString);
  R := High(UnicodeString);
  R := High(RawByteString);
  R := High(TStr);
  R := Low(TStr);
  R := Low(AnsiString);
  R := High(RB);
  R := Low(US);
  R := High(I);
  R := High(CR);
  R := High(PR);
  R := High(RF);
  R := High(PC);
  R := High(Cu);
  R := High(TObjClass);
  R := High(TProc);
  R := High(IInterface);
  R := High(A2);
  R := High(TA2);
  R := Low(TE);
  R := High(TE);
  R := Low(TBigIdx);
  R := High(BI);
  R := Low(TCI);
  R := High(TChI);
  R := High('abc');
  R := Low('abc');
  R := High(5);
  R := High(Boolean);
  R := High(A2[0]);
  R := High(Real);
  R := High(TRec);
  R := High(Pointer);
  R := High(Variant);
end.
