using System.Globalization;
using System.Xml;

namespace SepaKit.Pain001.Xml;

/// <summary>Writes the model as XML. The order of the elements is defined by the schema.</summary>
internal sealed class MessageWriter(XmlWriter writer, Pain001Version version)
{
    private readonly string _namespace = Schemas.GetNamespace(version);

    public void Write(Pain001Message message)
    {
        writer.WriteStartDocument();
        writer.WriteStartElement("Document", _namespace);
        Element("CstmrCdtTrfInitn", () =>
        {
            Element("GrpHdr", () =>
            {
                Text("MsgId", message.MessageId);
                Text("CreDtTm", message.CreatedAt.ToString());
                Text("NbOfTxs", Format(message.DeclaredTransactionCount));
                OptionalText("CtrlSum", Format(message.DeclaredControlSum));
                WriteParty("InitgPty", message.InitiatingParty);
            });

            foreach (var batch in message.Batches)
            {
                Element("PmtInf", () => WriteBatch(batch));
            }
        });
        writer.WriteEndElement();
        writer.WriteEndDocument();
    }

    private void WriteBatch(PaymentBatch batch)
    {
        Text("PmtInfId", batch.Id);
        Text("PmtMtd", Codes.ToCode(batch.Method));
        OptionalText("BtchBookg", batch.BatchBooking is { } booking ? XmlConvert.ToString(booking) : null);
        OptionalText("NbOfTxs", batch.DeclaredTransactionCount is { } count ? Format(count) : null);
        OptionalText("CtrlSum", Format(batch.DeclaredControlSum));
        WritePaymentType(batch.ServiceLevel, batch.CategoryPurpose);
        WriteExecutionDate(batch.RequestedExecutionDate);
        WriteParty("Dbtr", batch.Debtor);
        WriteAccount("DbtrAcct", batch.DebtorAccount);
        WriteDebtorAgent(batch.DebtorAgent);
        WriteParty("UltmtDbtr", batch.UltimateDebtor);
        WriteChargeBearer(batch.ChargeBearer);

        foreach (var transfer in batch.Transfers)
        {
            Element("CdtTrfTxInf", () => WriteTransfer(transfer));
        }
    }

    private void WriteTransfer(CreditTransfer transfer)
    {
        Element("PmtId", () =>
        {
            OptionalText("InstrId", transfer.InstructionId);
            Text("EndToEndId", transfer.EndToEndId);
        });
        WritePaymentType(transfer.ServiceLevel, transfer.CategoryPurpose);
        Element("Amt", () =>
        {
            writer.WriteStartElement("InstdAmt", _namespace);
            writer.WriteAttributeString("Ccy", transfer.Amount.Currency.Value);
            writer.WriteString(Format(transfer.Amount.Amount));
            writer.WriteEndElement();
        });
        WriteChargeBearer(transfer.ChargeBearer);
        WriteParty("UltmtDbtr", transfer.UltimateDebtor);
        if (transfer.CreditorAgent is { } agent)
        {
            Element("CdtrAgt", () => Element("FinInstnId", () => WriteBic(agent)));
        }

        WriteParty("Cdtr", transfer.Creditor);
        WriteAccount("CdtrAcct", transfer.CreditorAccount);
        WriteParty("UltmtCdtr", transfer.UltimateCreditor);
        WriteCode("Purp", transfer.Purpose);
        WriteRemittance(transfer.Remittance);
    }

    private void WriteExecutionDate(DateOnly date)
    {
        var text = date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        if (version == Pain001Version.V03)
        {
            Text("ReqdExctnDt", text);
        }
        else
        {
            Element("ReqdExctnDt", () => Text("Dt", text));
        }
    }

    private void WriteBic(Bic bic) => Text(version == Pain001Version.V03 ? "BIC" : "BICFI", bic.Value);

    private void WritePaymentType(string? serviceLevel, string? categoryPurpose)
    {
        if (serviceLevel is null && categoryPurpose is null)
        {
            return;
        }

        Element("PmtTpInf", () =>
        {
            WriteCode("SvcLvl", serviceLevel);
            WriteCode("CtgyPurp", categoryPurpose);
        });
    }

    // The schema requires DbtrAgt. The EPC guidelines define NOTPROVIDED for a missing BIC.
    private void WriteDebtorAgent(Bic? bic) =>
        Element("DbtrAgt", () => Element("FinInstnId", () =>
        {
            if (bic is null)
            {
                Element("Othr", () => Text("Id", MessageReader.NotProvided));
            }
            else
            {
                WriteBic(bic);
            }
        }));

    private void WriteChargeBearer(ChargeBearer? bearer) =>
        OptionalText("ChrgBr", bearer is { } value ? Codes.ToCode(value) : null);

    private void WriteAccount(string name, AccountId? account)
    {
        if (account is null)
        {
            return;
        }

        Element(name, () => Element("Id", () =>
        {
            if (account.IsIban)
            {
                Text("IBAN", account.Value);
            }
            else
            {
                Element("Othr", () => Text("Id", account.Value));
            }
        }));
    }

    private void WriteParty(string name, Party? party)
    {
        if (party is null)
        {
            return;
        }

        Element(name, () =>
        {
            OptionalText("Nm", party.Name);
            WriteAddress(party.Address);
            WritePartyId(party.Id);
        });
    }

    private void WriteAddress(PostalAddress? address)
    {
        if (address is null)
        {
            return;
        }

        Element("PstlAdr", () =>
        {
            OptionalText("StrtNm", address.StreetName);
            OptionalText("BldgNb", address.BuildingNumber);
            OptionalText("PstCd", address.PostCode);
            OptionalText("TwnNm", address.TownName);
            OptionalText("Ctry", address.Country);
            foreach (var line in address.Lines)
            {
                Text("AdrLine", line);
            }
        });
    }

    private void WritePartyId(PartyId? id)
    {
        if (id is null)
        {
            return;
        }

        Element("Id", () => Element(id.Kind == PartyKind.Organisation ? "OrgId" : "PrvtId", () => Element("Othr", () =>
        {
            Text("Id", id.Value);
            WriteCode("SchmeNm", id.SchemeCode);
            OptionalText("Issr", id.Issuer);
        })));
    }

    private void WriteRemittance(RemittanceInformation? remittance)
    {
        if (remittance is null)
        {
            return;
        }

        Element("RmtInf", () =>
        {
            foreach (var text in remittance.Texts)
            {
                Text("Ustrd", text);
            }

            foreach (var reference in remittance.CreditorReferences)
            {
                Element("Strd", () => Element("CdtrRefInf", () =>
                {
                    Element("Tp", () =>
                    {
                        Element("CdOrPrtry", () => Text("Cd", MessageReader.StructuredCreditorReference));
                        OptionalText("Issr", reference.Issuer);
                    });
                    Text("Ref", reference.Value);
                }));
            }
        });
    }

    private void WriteCode(string name, string? code)
    {
        if (code is not null)
        {
            Element(name, () => Text("Cd", code));
        }
    }

    private void Element(string name, Action writeContent)
    {
        writer.WriteStartElement(name, _namespace);
        writeContent();
        writer.WriteEndElement();
    }

    private void Text(string name, string value) => writer.WriteElementString(name, _namespace, value);

    private void OptionalText(string name, string? value)
    {
        if (value is not null)
        {
            Text(name, value);
        }
    }

    private static string Format(long value) => value.ToString(CultureInfo.InvariantCulture);

    private static string Format(decimal value) => value.ToString(CultureInfo.InvariantCulture);

    private static string? Format(decimal? value) => value is { } number ? Format(number) : null;
}
