import assert from "node:assert/strict";
import test from "node:test";

import { validateMedicalPlan } from "../src/medical-plan.js";

const validPlan = {
  memberId: "MEM-001",
  planId: "PLAN-GOLD",
  status: "active",
  coverageType: "self",
  benefits: [{ code: "PCP", copay: 20 }],
  effectiveDate: "2026-01-01",
};

test("accepts a valid medical plan", () => {
  assert.deepEqual(validateMedicalPlan(validPlan), { valid: true, errors: [] });
});

test("rejects missing member and plan identifiers", () => {
  const result = validateMedicalPlan({
    ...validPlan,
    memberId: "",
    planId: "",
  });

  assert.equal(result.valid, false);
  assert.deepEqual(result.errors, [
    "memberId is required",
    "planId is required",
  ]);
});

test("rejects invalid benefits and dates", () => {
  const result = validateMedicalPlan({
    ...validPlan,
    benefits: [{ code: "", copay: -5 }],
    effectiveDate: "2026-02-30",
  });

  assert.equal(result.valid, false);
  assert.ok(result.errors.includes(
    "each benefit requires a code and a non-negative numeric copay",
  ));
  assert.ok(result.errors.includes("effectiveDate must be a valid ISO date"));
});

test("rejects expiration before effective date", () => {
  const result = validateMedicalPlan({
    ...validPlan,
    expirationDate: "2025-12-31",
  });

  assert.equal(result.valid, false);
  assert.ok(result.errors.includes(
    "expirationDate cannot be before effectiveDate",
  ));
});
