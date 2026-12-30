import * as Print from "expo-print";
import type { MedicalRecord, Prescription } from "../../api/types";
import { day } from "../../format";

// Everything typed by people is escaped before it becomes part of the printed page.
const escape = (value: string) =>
  value.replace(/[&<>"']/g, (character) => `&#${character.charCodeAt(0)};`);

// Opens the system print dialog, which can also save the page as a PDF.
export function printPrescription(record: MedicalRecord, prescription: Prescription, title: string, direction: "ltr" | "rtl") {
  const items = prescription.items
    .map(
      (item) =>
        `<li><b>${escape(item.medicationName)}</b> — ${escape(item.dosage)}, ${escape(item.frequency)}, ${escape(item.duration)}` +
        `${item.instructions ? `<br>${escape(item.instructions)}` : ""}</li>`,
    )
    .join("");
  return Print.printAsync({
    html:
      `<html dir="${direction}"><body style="font-family:sans-serif;padding:24px">` +
      `<h2>Clinova · ${escape(title)}</h2>` +
      `<p>${escape(record.doctor)} · ${day(record.visitDate)}</p>` +
      `<ul>${items}</ul>` +
      `<p>${escape(prescription.generalInstructions ?? "")}</p></body></html>`,
  });
}
