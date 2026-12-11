(() => {
  const header = document.querySelector(".site-header");
  if (header) {
    const syncHeader = () => header.classList.toggle("is-scrolled", window.scrollY > 20);
    syncHeader();
    window.addEventListener("scroll", syncHeader, { passive: true });
  }

  document.querySelectorAll(".mobile-nav a").forEach((link) => {
    link.addEventListener("click", () => {
      const menu = link.closest("details");
      if (menu) menu.open = false;
    });
  });

  document.querySelectorAll("[data-rich-editor]").forEach((editor) => {
    const content = editor.querySelector("[data-rich-content]");
    const hidden = editor.querySelector("[data-rich-input]");
    const toolbar = editor.querySelector(".rich-editor-toolbar");
    if (!content || !hidden || !toolbar) return;

    const sync = () => {
      hidden.value = content.innerHTML.replace(/\u200b/g, "").trim();
      if (["<br>", "<p><br></p>", "<div><br></div>"].includes(hidden.value.toLowerCase())) hidden.value = "";
    };

    const activeBlock = (tag) => {
      const selection = window.getSelection();
      let node = selection?.anchorNode;
      if (node?.nodeType === Node.TEXT_NODE) node = node.parentElement;
      while (node && node !== content) {
        if (node.nodeType === Node.ELEMENT_NODE && node.tagName.toLowerCase() === tag) return true;
        node = node.parentNode;
      }
      return false;
    };

    const updateToolbar = () => {
      const selection = window.getSelection();
      if (!selection?.anchorNode || !content.contains(selection.anchorNode)) return;
      toolbar.querySelectorAll("[data-editor-command]").forEach((button) => {
        const command = button.dataset.editorCommand;
        let pressed = false;
        if (["bold", "italic", "strikeThrough", "insertUnorderedList", "insertOrderedList"].includes(command)) {
          try { pressed = document.queryCommandState(command); } catch { pressed = false; }
        } else if (command === "heading") pressed = activeBlock("h2");
        else if (command === "quote") pressed = activeBlock("blockquote");
        else if (command === "code") pressed = activeBlock("code");
        button.setAttribute("aria-pressed", String(pressed));
        button.classList.toggle("is-active", pressed);
      });
    };

    const toggleInlineCode = () => {
      const selection = window.getSelection();
      if (!selection?.rangeCount || !content.contains(selection.anchorNode)) return;
      let node = selection.anchorNode;
      if (node?.nodeType === Node.TEXT_NODE) node = node.parentElement;
      const currentCode = node?.closest?.("code");
      if (currentCode && content.contains(currentCode)) {
        const parent = currentCode.parentNode;
        while (currentCode.firstChild) parent.insertBefore(currentCode.firstChild, currentCode);
        parent.removeChild(currentCode);
        return;
      }

      const range = selection.getRangeAt(0);
      const selectedText = range.toString();
      const code = document.createElement("code");
      code.textContent = selectedText || "\u200b";
      range.deleteContents();
      range.insertNode(code);
      range.setStart(code.firstChild, code.textContent.length);
      range.collapse(true);
      selection.removeAllRanges();
      selection.addRange(range);
    };

    toolbar.querySelectorAll("[data-editor-command]").forEach((button) => {
      button.addEventListener("mousedown", (event) => event.preventDefault());
      button.addEventListener("click", () => {
        const command = button.dataset.editorCommand;
        content.focus();
        if (command === "code") toggleInlineCode();
        else if (command === "heading") document.execCommand("formatBlock", false, button.dataset.editorValue || "h2");
        else if (command === "quote") document.execCommand("formatBlock", false, "blockquote");
        else if (command === "bullet") document.execCommand("insertUnorderedList");
        else if (command === "ordered") document.execCommand("insertOrderedList");
        else document.execCommand(command);
        sync();
        updateToolbar();
      });
    });

    content.addEventListener("input", sync);
    content.addEventListener("keyup", updateToolbar);
    content.addEventListener("mouseup", updateToolbar);
    document.addEventListener("selectionchange", updateToolbar);
    sync();
  });

  document.querySelectorAll("[data-cover-uploader]").forEach((uploader) => {
    const fileInput = uploader.querySelector("[data-cover-file]");
    const dropZone = uploader.querySelector("[data-cover-drop-zone]");
    const preview = uploader.querySelector("[data-cover-preview]");
    const previewImage = uploader.querySelector("[data-cover-image]");
    const removeButton = uploader.querySelector("[data-cover-remove]");
    const removeField = uploader.querySelector("[data-remove-cover]");
    const error = uploader.querySelector("[data-cover-error]");
    if (!fileInput || !dropZone || !preview || !previewImage || !removeButton || !removeField || !error) return;

    let previewObjectUrl = "";
    const showPreview = (source) => {
      previewImage.src = source;
      preview.classList.remove("is-hidden");
      dropZone.classList.add("is-hidden");
    };
    const showDropZone = () => {
      preview.classList.add("is-hidden");
      dropZone.classList.remove("is-hidden");
      previewImage.removeAttribute("src");
    };

    dropZone.addEventListener("click", () => fileInput.click());
    fileInput.addEventListener("change", () => {
      error.textContent = "";
      const file = fileInput.files?.[0];
      if (!file) return;
      const allowedTypes = ["image/jpeg", "image/png", "image/webp", "image/gif"];
      const allowedExtensions = /\.(jpe?g|png|webp|gif)$/i;
      if ((file.type && !allowedTypes.includes(file.type)) || !allowedExtensions.test(file.name)) {
        fileInput.value = "";
        error.textContent = "Choose a JPG, PNG, WebP, or GIF image.";
        return;
      }
      if (file.size > 4 * 1024 * 1024) {
        fileInput.value = "";
        error.textContent = "The cover image must be 4 MB or smaller.";
        return;
      }
      if (previewObjectUrl) URL.revokeObjectURL(previewObjectUrl);
      previewObjectUrl = URL.createObjectURL(file);
      removeField.value = "false";
      showPreview(previewObjectUrl);
    });

    removeButton.addEventListener("click", () => {
      fileInput.value = "";
      removeField.value = "true";
      error.textContent = "";
      if (previewObjectUrl) URL.revokeObjectURL(previewObjectUrl);
      previewObjectUrl = "";
      showDropZone();
    });
  });

  document.querySelectorAll("form").forEach((form) => {
    form.addEventListener("submit", () => {
      form.querySelectorAll("[data-rich-editor]").forEach((editor) => {
        const content = editor.querySelector("[data-rich-content]");
        const hidden = editor.querySelector("[data-rich-input]");
        if (content && hidden) hidden.value = content.innerHTML.replace(/\u200b/g, "").trim();
      });
    });
  });
})();
