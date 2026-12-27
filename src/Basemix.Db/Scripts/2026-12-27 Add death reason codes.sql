ALTER TABLE death_reason ADD COLUMN code TEXT NULL;
ALTER TABLE death_reason ADD COLUMN is_builtin BOOLEAN NOT NULL DEFAULT FALSE;
ALTER TABLE death_reason ADD COLUMN hidden BOOLEAN NOT NULL DEFAULT FALSE;

UPDATE death_reason
SET code = CASE reason
    WHEN 'Accident'                              THEN 'basemix:builtin:accident'
    WHEN 'Tumor/Mass'                            THEN 'basemix:builtin:tumor_mass'
    WHEN 'Tumor/Mass - Abdominal'                THEN 'basemix:builtin:tumor_mass_abdominal'
    WHEN 'Tumor/Mass - Mammary'                  THEN 'basemix:builtin:tumor_mass_mammary'
    WHEN 'Tumor/Mass - Zymbal''s Gland'          THEN 'basemix:builtin:tumor_mass_zymbals_gland'
    WHEN 'Tumor/Mass - Bladder'                  THEN 'basemix:builtin:tumor_mass_bladder'
    WHEN 'Respiratory'                           THEN 'basemix:builtin:respiratory'
    WHEN 'Respiratory - Chronic'                 THEN 'basemix:builtin:respiratory_chronic'
    WHEN 'Respiratory - Acute'                   THEN 'basemix:builtin:respiratory_acute'
    WHEN 'Respiratory - Consolidated Lungs'      THEN 'basemix:builtin:respiratory_consolidated_lungs'
    WHEN 'Abscess'                               THEN 'basemix:builtin:abscess'
    WHEN 'Abscess - Facial'                      THEN 'basemix:builtin:abscess_facial'
    WHEN 'Pregnancy'                             THEN 'basemix:builtin:pregnancy'
    WHEN 'Birthing Difficulties'                 THEN 'basemix:builtin:birthing_difficulties'
    WHEN 'Urinary Tract'                         THEN 'basemix:builtin:urinary_tract'
    WHEN 'Urinary Tract - Infection'             THEN 'basemix:builtin:urinary_tract_infection'
    WHEN 'Renal'                                 THEN 'basemix:builtin:renal'
    WHEN 'Renal - Kidney Failure'                THEN 'basemix:builtin:renal_kidney_failure'
    WHEN 'Heart'                                 THEN 'basemix:builtin:heart'
    WHEN 'Heart - Heart Failure'                 THEN 'basemix:builtin:heart_heart_failure'
    WHEN 'Neurological'                          THEN 'basemix:builtin:neurological'
    WHEN 'Neurological - Pituitary/Brain tumour' THEN 'basemix:builtin:neurological_pituitary_brain_tumour'
    WHEN 'Neurological - Stroke'                 THEN 'basemix:builtin:neurological_stroke'
    WHEN 'Infection'                             THEN 'basemix:builtin:infection'
    WHEN 'Infection - Systemic'                  THEN 'basemix:builtin:infection_systemic'
    WHEN 'Sudden Death'                          THEN 'basemix:builtin:sudden_death'
    WHEN 'Operation - Complications'             THEN 'basemix:builtin:operation_complications'
    WHEN 'Operation - Post-op complications'     THEN 'basemix:builtin:operation_post_op_complications'
    WHEN 'Malocclusion'                          THEN 'basemix:builtin:malocclusion'
    WHEN 'Virus'                                 THEN 'basemix:builtin:virus'
    WHEN 'Virus - Sendai'                        THEN 'basemix:builtin:virus_sendai'
    WHEN 'Virus - SDAV'                          THEN 'basemix:builtin:virus_sdav'
    ELSE NULL
END,
    is_builtin = CASE reason
    WHEN 'Accident'                              THEN TRUE
    WHEN 'Tumor/Mass'                            THEN TRUE
    WHEN 'Tumor/Mass - Abdominal'                THEN TRUE
    WHEN 'Tumor/Mass - Mammary'                  THEN TRUE
    WHEN 'Tumor/Mass - Zymbal''s Gland'          THEN TRUE
    WHEN 'Tumor/Mass - Bladder'                  THEN TRUE
    WHEN 'Respiratory'                           THEN TRUE
    WHEN 'Respiratory - Chronic'                 THEN TRUE
    WHEN 'Respiratory - Acute'                   THEN TRUE
    WHEN 'Respiratory - Consolidated Lungs'      THEN TRUE
    WHEN 'Abscess'                               THEN TRUE
    WHEN 'Abscess - Facial'                      THEN TRUE
    WHEN 'Pregnancy'                             THEN TRUE
    WHEN 'Birthing Difficulties'                 THEN TRUE
    WHEN 'Urinary Tract'                         THEN TRUE
    WHEN 'Urinary Tract - Infection'             THEN TRUE
    WHEN 'Renal'                                 THEN TRUE
    WHEN 'Renal - Kidney Failure'                THEN TRUE
    WHEN 'Heart'                                 THEN TRUE
    WHEN 'Heart - Heart Failure'                 THEN TRUE
    WHEN 'Neurological'                          THEN TRUE
    WHEN 'Neurological - Pituitary/Brain tumour' THEN TRUE
    WHEN 'Neurological - Stroke'                 THEN TRUE
    WHEN 'Infection'                             THEN TRUE
    WHEN 'Infection - Systemic'                  THEN TRUE
    WHEN 'Sudden Death'                          THEN TRUE
    WHEN 'Operation - Complications'             THEN TRUE
    WHEN 'Operation - Post-op complications'     THEN TRUE
    WHEN 'Malocclusion'                          THEN TRUE
    WHEN 'Virus'                                 THEN TRUE
    WHEN 'Virus - Sendai'                        THEN TRUE
    WHEN 'Virus - SDAV'                          THEN TRUE
    ELSE FALSE
END;

-- Any rows not matching the seeded list are treated as legacy custom reasons
UPDATE death_reason
SET code = 'local:legacy-' || id,
    is_builtin = FALSE
WHERE code IS NULL;

CREATE UNIQUE INDEX IF NOT EXISTS death_reason_code_uq ON death_reason (code);
