
document.addEventListener("DOMContentLoaded", function () {
    // =========================================================
    // 1. PROFILE TYPE PANEL SWITCHER
    // =========================================================
    const profileSelect = document.getElementById("profileTypeSelect");
    const profileBadge = document.getElementById("activeProfileBadge");
    const allPanels = document.querySelectorAll(".profile-panel");

    const panelMapping = {
        "EV": "panel-EVER",
        "ER": "panel-EVER",
        "IPS": "panel-IPSSOLAR",
        "SOLAR": "panel-IPSSOLAR",
        "LIION": "panel-LIION"
    };

    function updateProfileView() {
        if (!profileSelect) return;
        const selectedValue = profileSelect.value;
        const selectedText = profileSelect.options[profileSelect.selectedIndex].text;

        if (profileBadge) {
            profileBadge.textContent = selectedText;
        }

        allPanels.forEach(panel => panel.classList.add("d-none"));

        const targetPanelId = panelMapping[selectedValue];
        const targetPanel = document.getElementById(targetPanelId);
        if (targetPanel) {
            targetPanel.classList.remove("d-none");
        }
    }

    if (profileSelect) {
        profileSelect.addEventListener("change", updateProfileView);
        updateProfileView();
    }

    // =========================================================
    // 2. COMPLAIN TYPE CHECKBOXES COUNTER & CLEAR ALL
    // =========================================================
    const complainCheckboxes = document.querySelectorAll('.complain-chk');
    const complainCountBadge = document.getElementById('complainCountBadge');
    const btnClearComplains = document.getElementById('btnClearComplains');

    function updateComplainCount() {
        const count = document.querySelectorAll('.complain-chk:checked').length;
        if (complainCountBadge) {
            complainCountBadge.textContent = `${count} Selected`;
        }
    }

    complainCheckboxes.forEach(chk => chk.addEventListener('change', updateComplainCount));
    if (btnClearComplains) {
        btnClearComplains.addEventListener('click', function () {
            complainCheckboxes.forEach(chk => chk.checked = false);
            updateComplainCount();
        });
    }
    updateComplainCount();

    // =========================================================
    // 3. PENDING JOB MODAL SELECTION & CUSTOMER INFO FETCH
    // =========================================================
    const btnConfirmSelectJob = document.getElementById("btnConfirmSelectJob");
    if (btnConfirmSelectJob) {
        btnConfirmSelectJob.addEventListener("click", async function () {
            const checked = document.querySelector('input[name="rdoSelectedJob"]:checked');
            if (!checked) {
                alert("Please select a pending job first.");
                return;
            }

            const jobNo = checked.value;
            const confirmBtn = this;
            const originalText = confirmBtn.textContent;

            confirmBtn.disabled = true;
            confirmBtn.textContent = "Loading...";

            const applyLoadedFontStyle = (el, isDisabled) => {
                if (!el) return;
                el.style.setProperty("color", "#0f172a", "important");
                el.style.setProperty("-webkit-text-fill-color", "#0f172a", "important");
                el.style.setProperty("font-weight", "600", "important");
                if (isDisabled) {
                    el.style.setProperty("background-color", "#e9ecef", "important");
                    el.style.setProperty("opacity", "1", "important");
                } else {
                    el.style.removeProperty("background-color");
                    el.style.removeProperty("opacity");
                }
            };

            try {
                const url = `?handler=CustomerInfo&jobNo=${encodeURIComponent(jobNo)}`;
                const response = await fetch(url, {
                    headers: { "Accept": "application/json" }
                });

                if (!response.ok) {
                    throw new Error(`Request failed with status ${response.status}`);
                }

                const data = await response.json();

                // Always-disabled fields after load
                const lockedValues = {
                    "txtJob": data.jobNo ?? data.JobNo ?? jobNo,
                    "txtJobNo": data.jobNo ?? data.JobNo ?? jobNo,
                    "Input_CustomerMobile": data.primaryPhone ?? data.PrimaryPhone ?? ""
                };

                Object.entries(lockedValues).forEach(([id, val]) => {
                    const el = document.getElementById(id);
                    if (el) {
                        el.value = val;
                        el.disabled = true;
                        applyLoadedFontStyle(el, true);
                    }
                });

                // Editable customer fields
                const editableUpdates = {
                    "Input_CustomerName": data.customerName ?? data.CustomerName ?? "",
                    "Input_CustomerMobileAlt": data.alternatePhone ?? data.AlternatePhone ?? "",
                    "Input_Address": data.address ?? data.Address ?? "",
                    "txtBarcodeSearch": data.serialNumber ?? data.SerialNumber ?? ""
                };

                Object.entries(editableUpdates).forEach(([id, val]) => {
                    const el = document.getElementById(id);
                    if (el) {
                        el.value = val;
                        el.disabled = false;
                        el.readOnly = false;
                        applyLoadedFontStyle(el, false);
                    }
                });

                // Check Complain Type checkboxes from IssueCategory (scoped to .complain-chk)
                const rawIssues = data.issueCategory ?? data.IssueCategory ?? "";
                const selectedIssues = rawIssues
                    .split(",")
                    .map(item => item.trim().toLowerCase())
                    .filter(item => item.length > 0);

                complainCheckboxes.forEach(cb => {
                    const valMatch = (cb.value || "").trim().toLowerCase();
                    const labelEl = cb.id ? document.querySelector(`label[for="${cb.id}"]`) : cb.closest("label, .form-check, div");
                    const textMatch = labelEl ? labelEl.textContent.trim().toLowerCase() : "";

                    const shouldCheck = selectedIssues.includes(valMatch) || selectedIssues.includes(textMatch);

                    if (cb.checked !== shouldCheck) {
                        cb.checked = shouldCheck;
                        cb.dispatchEvent(new Event("change", { bubbles: true }));
                    }
                });

                const modalEl = document.getElementById("pendingJobsModal");
                const modalInstance = bootstrap.Modal.getInstance(modalEl) || new bootstrap.Modal(modalEl);

                const cleanupModalState = () => {
                    document.querySelectorAll(".modal-backdrop").forEach(b => b.remove());
                    document.body.classList.remove("modal-open");
                    document.body.style.removeProperty("overflow");
                    document.body.style.removeProperty("padding-right");
                    document.documentElement.style.removeProperty("overflow");
                };

                modalEl.addEventListener("hidden.bs.modal", function onHidden() {
                    modalEl.removeEventListener("hidden.bs.modal", onHidden);
                    cleanupModalState();
                });

                modalInstance.hide();

                setTimeout(() => {
                    if (!modalEl.classList.contains("show")) {
                        cleanupModalState();
                    }
                }, 350);
            } catch (err) {
                console.error("Error loading customer info:", err);
                alert("Failed to load customer information. Please try again.");
            } finally {
                confirmBtn.disabled = false;
                confirmBtn.textContent = originalText;
            }
        });
    }









});